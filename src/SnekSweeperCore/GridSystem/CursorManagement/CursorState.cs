namespace SnekSweeperCore.GridSystem.CursorManagement;

public closed record CursorState
{
    public sealed record Free(GridIndex Index) : CursorState;
    public sealed record Locked(GridIndex Index) : CursorState;
    public sealed record Hidden : CursorState;
}

/// <summary>光标能不能动、被钉在哪。与设备无关：鼠标、手柄共用同一套策略。</summary>
public closed record CursorPolicy
{
    public sealed record Free : CursorPolicy;
    public sealed record LockedTo(GridIndex Index) : CursorPolicy;
}

public static class CursorStateExtensions
{
    extension(CursorState)
    {
        /// <summary>呈现态只是 (策略, 位置) 的投影，不是独立于位置的状态。</summary>
        public static CursorState From(CursorPolicy policy, CursorLocation location) => policy switch
        {
            CursorPolicy.LockedTo lockedTo => new CursorState.Locked(lockedTo.Index),
            CursorPolicy.Free => location switch
            {
                CursorLocation.OnGrid onGrid => new CursorState.Free(onGrid.Index),
                CursorLocation.OffGrid => new CursorState.Hidden(),
            },
        };
    }
}
