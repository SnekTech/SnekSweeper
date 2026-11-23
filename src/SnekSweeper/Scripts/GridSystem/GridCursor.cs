using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace SnekSweeper.GridSystem;

public partial class GridCursor : Sprite2D, IGridCursor
{
    const int CursorZIndex = 1;
    static readonly Color OriginalColor = Colors.White;
    static readonly Color LockedColor = Colors.Blue;

    CursorPolicy _policy = new CursorPolicy.Free();
    CursorLocation _cursorLocation = new CursorLocation.OffGrid();

    public override void _Ready()
    {
        ZIndex = CursorZIndex;
        Refresh();
    }

    public void SetCursorPolicy(CursorPolicy policy)
    {
        _policy = policy;
        Refresh();
    }

    public void ShowAt(CursorLocation cursorLocation)
    {
        _cursorLocation = cursorLocation;
        Refresh();
    }

    void Refresh() => ApplyState(CursorState.From(_policy, _cursorLocation));

    void ApplyState(CursorState next)
    {
        Action applyFn = next switch
        {
            CursorState.Free free => () => ApplyFree(free),
            CursorState.Locked locked => () => ApplyLocked(locked),
            CursorState.Hidden => ApplyHidden,
        };

        applyFn();
        return;

        void ApplyFree(CursorState.Free free)
        {
            Show();
            Position = free.Index.ToPosition();
            SelfModulate = OriginalColor;
        }

        void ApplyLocked(CursorState.Locked locked)
        {
            Show();
            Position = locked.Index.ToPosition();
            SelfModulate = LockedColor;
        }

        void ApplyHidden() => Hide();
    }
}
