namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 相对定位设备（DPad / 摇杆 / 方向键）在网格上的光标。
/// 光标域里<b>唯一有状态</b>的部分：绝对定位（鼠标）每个事件都自带绝对位置，是零状态的纯函数。
/// </summary>
/// <param name="Size">网格尺寸，越界钳制用。</param>
/// <param name="Index">当前所在格。</param>
/// <param name="Hold">按住状态：既决定"该不该再走一步"，也充当滞回的记忆。</param>
public readonly record struct CursorNavigator(GridSize Size, GridIndex Index, RepeatHold Hold);

/// <summary>
/// 相对定位的"手感"：连续输入 → 离散步进的全部阈值与节奏。
/// <para>
/// 死区 / 滞回<b>只在这里定义一处</b>：设备层不再做任何阈值判断，也不再用 action 死区预先缩放轴值。
/// 否则同一个手感会被两处参数叠加，"调出来的数字"和"实际感受"对不上。
/// </para>
/// </summary>
public readonly record struct CursorFeel(
    float EnterThreshold,
    float ExitThreshold,
    double InitialDelaySeconds,
    double IntervalSeconds)
{
    public static CursorFeel Default => new(
        EnterThreshold: 0.5f,
        ExitThreshold: 0.35f,
        InitialDelaySeconds: 0.35,
        IntervalSeconds: 0.09);
}

/// <summary>
/// 按住状态。Idle 与 Held 的差别只有"下次该在什么时候再走一步"，
/// 所以不再拆成"首次等待 / 重复中"两个 case —— 那是同一个东西的两种参数化。
/// </summary>
public closed record RepeatHold
{
    public sealed record Idle : RepeatHold
    {
        public static Idle Instance { get; } = new();
    }

    public sealed record Held(CursorDirection Direction, double NextFireAt) : RepeatHold;
}

/// <summary>
/// 归一化后的导航事件。设备差异（DPad / 摇杆 / 方向键）在 Godot 适配层被吃掉，
/// 到这里只剩"瞄向哪里 / 强制落点"两件事。
/// <para>
/// <see cref="Aim"/> 携带的是<b>连续</b>轴向量而不是离散方向：从连续输入里提炼方向
///（死区、滞回、主轴选择）和重复节奏一样属于手感，所以一起留在这里。
/// 零向量 = 没有方向，不需要额外的 Neutral 事件。
/// </para>
/// </summary>
public closed record NavigationEvent
{
    /// <summary>轴此刻的瞄准向量。同一个方向反复发送 = 时间推进（到点才走一步）。</summary>
    public sealed record Aim(float X, float Y, double Now) : NavigationEvent;

    /// <summary>把光标强制放到某格（开局 / 换定位来源）。</summary>
    public sealed record PlaceAt(GridIndex Index) : NavigationEvent;
}

public static class CursorNavigatorExtensions
{
    extension(CursorNavigator navigator)
    {
        public static CursorNavigator Initial(GridSize size, GridIndex index) =>
            new(size, index, RepeatHold.Idle.Instance);

        /// <summary>
        /// 纯状态转移。光标"没动"不是一个需要报告的结果 —— 它就是 <see cref="Index"/> 原样。
        /// <para>
        /// 锁定期位置由 <paramref name="policy"/> 决定：导航器只负责同步过来，从此刻起任何方向输入都不生效。
        /// 这样解锁后光标自然从锁定格继续，不需要调用方额外记得"别忘了把导航器搬过去"。
        /// </para>
        /// </summary>
        public CursorNavigator Step(NavigationEvent @event, CursorPolicy policy, CursorFeel feel)
        {
            if (policy is CursorPolicy.LockedTo locked)
                return navigator with { Index = locked.Index, Hold = RepeatHold.Idle.Instance };

            return @event switch
            {
                NavigationEvent.PlaceAt placed =>
                    navigator with { Index = placed.Index, Hold = RepeatHold.Idle.Instance },

                NavigationEvent.Aim aim =>
                    navigator.AimAt(aim, feel),
            };
        }

        /// <summary>
        /// 连续向量 → 一步（或不动）。滞回的记忆就是 <see cref="RepeatHold"/> 本身：
        /// 正按着某方向时用退出阈值，否则用进入阈值。
        /// </summary>
        CursorNavigator AimAt(NavigationEvent.Aim aim, CursorFeel feel)
        {
            var (direction, strength) = Dominant(aim.X, aim.Y);
            var isHolding = navigator.Hold is RepeatHold.Held held && held.Direction == direction;
            var threshold = isHolding ? feel.ExitThreshold : feel.EnterThreshold;

            if (strength < threshold) return navigator.ReleaseHold();

            return isHolding
                ? navigator.RepeatIfDue(aim.Now, feel)
                : navigator.SteerTo(direction, aim.Now, feel);
        }

        /// <summary>方向变了（或刚按下）：立刻走一步并重新开始首次延迟。</summary>
        CursorNavigator SteerTo(CursorDirection direction, double now, CursorFeel feel) => navigator.MovedBy(direction) with
        {
            Hold = new RepeatHold.Held(direction, now + feel.InitialDelaySeconds),
        };

        /// <summary>同一方向按住：到点才再走一步。撞墙时继续"按住"但位置不变。</summary>
        CursorNavigator RepeatIfDue(double now, CursorFeel feel) => navigator.Hold switch
        {
            RepeatHold.Held held when now >= held.NextFireAt => navigator.MovedBy(held.Direction) with
            {
                Hold = new RepeatHold.Held(held.Direction, now + feel.IntervalSeconds),
            },
            _ => navigator,
        };

        /// <summary>已经松开就原样返回，避免空闲时每帧新建一个 <see cref="RepeatHold.Idle"/>。</summary>
        CursorNavigator ReleaseHold() => navigator.Hold switch
        {
            RepeatHold.Held => navigator with { Hold = RepeatHold.Idle.Instance },
            _ => navigator,
        };

        CursorNavigator MovedBy(CursorDirection direction) => navigator with
        {
            Index = navigator.Index.MovedBy(direction.Delta).ClampedTo(navigator.Size),
        };

        /// <summary>取主轴：|x| ≥ |y| 走左右，否则走上下。（y 正方向 = 向下。）</summary>
        static (CursorDirection Direction, float Strength) Dominant(float x, float y) =>
            MathF.Abs(x) >= MathF.Abs(y)
                ? (x > 0 ? CursorDirection.Right : CursorDirection.Left, MathF.Abs(x))
                : (y > 0 ? CursorDirection.Down : CursorDirection.Up, MathF.Abs(y));
    }
}
