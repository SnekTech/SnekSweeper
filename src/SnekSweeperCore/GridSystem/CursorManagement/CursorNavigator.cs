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
/// 到这里只剩"方向到场 / 松开 / 走时 / 强制落点"四件事。
/// </summary>
public closed record NavigationEvent
{
    /// <summary>方向到场（按下或方向改变）：立刻走一步，并登记下次重复时刻。</summary>
    public sealed record Steer(CursorDirection Direction, double Now) : NavigationEvent;

    /// <summary>方向释放（松开 / 摇杆回中）：停止重复。</summary>
    public sealed record Release : NavigationEvent;

    /// <summary>时间推进：只在按住且到点时才走一步。</summary>
    public sealed record Tick(double Now) : NavigationEvent;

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

                NavigationEvent.Release =>
                    navigator with { Hold = new RepeatHold.Idle() },

                NavigationEvent.Steer steer =>
                    navigator.MoveOneStep(steer.Direction) with
                    {
                        Hold = new RepeatHold.Held(steer.Direction, steer.Now + timing.InitialDelaySeconds),
                    },

                NavigationEvent.Tick tick =>
                    navigator.RepeatIfDue(tick.Now, timing),
            };
        }

        CursorNavigator MoveOneStep(CursorDirection direction) => navigator with
        {
            Index = navigator.Index.MovedBy(direction.Delta).ClampedTo(navigator.Size),
        };

        /// <summary>撞墙时继续"按住"但位置不变——松开再按才算新的一次输入。</summary>
        CursorNavigator RepeatIfDue(double now, RepeatTiming timing) =>
            navigator.Hold is RepeatHold.Held held && now >= held.NextFireAt
                ? navigator.MoveOneStep(held.Direction) with
                {
                    Hold = new RepeatHold.Held(held.Direction, now + timing.IntervalSeconds),
                }
                : navigator;
    }
}