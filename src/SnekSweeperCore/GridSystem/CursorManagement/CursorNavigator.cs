namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 相对定位设备（手柄 DPad / 摇杆 / 方向键）在网格上的光标。
/// 光标域里<b>唯一有状态</b>的部分：绝对定位（鼠标）每个事件都自带绝对位置，是零状态的纯函数。
/// </summary>
/// <param name="Size">网格尺寸，越界钳制用。</param>
/// <param name="Index">当前所在格。</param>
/// <param name="Hold">按住状态，决定"该不该再走一步"。</param>
public readonly record struct CursorNavigator(GridSize Size, GridIndex Index, RepeatHold Hold);

/// <summary>重复节奏：按住后先等 InitialDelaySeconds，之后每 IntervalSeconds 走一步。</summary>
public readonly record struct RepeatTiming(double InitialDelaySeconds, double IntervalSeconds)
{
    public static RepeatTiming Default => new(0.35, 0.09);
}

/// <summary>
/// 按住状态。Idle 与 Held 的差别只有"下次该在什么时候再走一步"，
/// 所以不再拆成"首次等待 / 重复中"两个 case —— 那是同一个东西的两种参数化。
/// </summary>
public closed record RepeatHold
{
    public sealed record Idle : RepeatHold;

    public sealed record Held(CursorDirection Direction, double NextFireAt) : RepeatHold;
}

/// <summary>
/// 归一化后的导航事件。设备差异（DPad / 摇杆轴 / 键盘）在 Godot 适配层被吃掉，
/// 到这里只剩"指向哪 / 回中 / 强制落点"三件事。
/// <para>
/// <see cref="PointAt"/> 是<b>幂等</b>的：它描述"轴此刻指向哪"，而不是"方向变了"。
/// 因此适配层可以每帧无脑发一次 —— 边沿判断、方向比较和重复时钟都在这里，不在设备层。
/// </para>
/// </summary>
public closed record NavigationEvent
{
    /// <summary>轴 / 方向键此刻指向某方向。同一方向重复发送 = 时间推进（到点才走一步）。</summary>
    public sealed record PointAt(CursorDirection Direction, double Now) : NavigationEvent;

    /// <summary>轴回中 / 松开。之后再指向某方向算一次新输入（立刻走一步并重新计时）。</summary>
    public sealed record Neutral : NavigationEvent;

    /// <summary>把光标强制放到某格（开局 / 换定位来源）。</summary>
    public sealed record PlaceAt(GridIndex Index) : NavigationEvent;
}

public static class CursorNavigatorExtensions
{
    extension(CursorNavigator navigator)
    {
        public static CursorNavigator Initial(GridSize size, GridIndex index) =>
            new(size, index, new RepeatHold.Idle());

        /// <summary>
        /// 纯状态转移。光标"没动"不是一个需要报告的结果 —— 它就是 <see cref="GridIndex"/> 原样。
        /// <para>
        /// 锁定期位置由 <paramref name="policy"/> 决定：导航器只负责同步过来，从此刻起任何方向输入都不生效。
        /// 这样解锁后光标自然从锁定格继续，不需要调用方额外记得"别忘了把导航器搬过去"。
        /// </para>
        /// </summary>
        public CursorNavigator Step(NavigationEvent @event, CursorPolicy policy, RepeatTiming timing)
        {
            if (policy is CursorPolicy.LockedTo locked)
                return navigator with { Index = locked.Index, Hold = new RepeatHold.Idle() };

            return @event switch
            {
                NavigationEvent.PlaceAt placed =>
                    navigator with { Index = placed.Index, Hold = new RepeatHold.Idle() },

                NavigationEvent.Neutral =>
                    navigator with { Hold = new RepeatHold.Idle() },

                NavigationEvent.PointAt point =>
                    navigator.Follow(point.Direction, point.Now, timing),
            };
        }

        /// <summary>同一方向按住 → 到点才再走一步；方向变了 → 立刻走一步并重新计时。</summary>
        CursorNavigator Follow(CursorDirection direction, double now, RepeatTiming timing) =>
            navigator.Hold switch
            {
                RepeatHold.Held held when held.Direction == direction => navigator.RepeatIfDue(now, timing),
                _ => navigator.MoveOneStep(direction) with
                {
                    Hold = new RepeatHold.Held(direction, now + timing.InitialDelaySeconds),
                },
            };

        CursorNavigator MoveOneStep(CursorDirection direction) => navigator with
        {
            Index = navigator.Index.MovedBy(direction.Delta).ClampedTo(navigator.Size),
        };

        /// <summary>撞墙时继续"按住"但位置不变——松开再按才算新的一次输入。</summary>
        CursorNavigator RepeatIfDue(double now, RepeatTiming timing) =>
            navigator.Hold switch
            {
                RepeatHold.Held held when now >= held.NextFireAt => navigator.MoveOneStep(held.Direction) with
                {
                    Hold = new RepeatHold.Held(held.Direction, now + timing.IntervalSeconds),
                },
                _ => navigator,
            };
    }
}