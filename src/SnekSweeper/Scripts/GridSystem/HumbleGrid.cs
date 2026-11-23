using System.Runtime.CompilerServices;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using SnekSweeper.CellSystem;
using SnekSweeper.CheatCodeSystem;
using SnekSweeper.Widgets;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;
using SnekSweeperCore.SaveLoad;
using SnekSweeperCore.SkinSystem;

namespace SnekSweeper.GridSystem;

[Meta(typeof(IAutoNode))]
[SceneTree]
public partial class HumbleGrid : Node2D, IHumbleGrid, ISceneScript
{
    public override void _Notification(int what) => this.Notify(what);

    [Chickensoft.AutoInject.Dependency]
    ISaveDataStore SaveData => this.DependOn<ISaveDataStore>();

    public override void _EnterTree()
    {
        GridInputListener.CursorLocationChanged += OnCursorLocationChanged;
    }

    public override void _ExitTree()
    {
        GridInputListener.CursorLocationChanged -= OnCursorLocationChanged;
    }

    public IHumbleCellCollection HumbleCellsContainer => CellsContainer;
    public IGridCursor GridCursor => Cursor;

    public void Init(GridSize gridSize, GridSkin skin)
    {
        GridInputListener.Init(gridSize);
        CellsContainer.InstantiateCells(gridSize, skin);
        GridCursor.ShowAt(new CursorLocation.OffGrid());
    }

    public void PlayCongratulationEffects() => CellsContainer.PlayShuffleEffect();

    public void TriggerInitEffects() => this.TriggerCheatCodeInitEffects(SaveData.State.ActivatedCheatCodeSet);

    public void ApplyGridOutcome(GridOutcome gridOutcome)
    {
        switch (gridOutcome)
        {
            case GridOutcome.BatchRevealed batchRevealed:
                CellsContainer.RenderSome(batchRevealed.Cells);
                break;
            case GridOutcome.BatchCovered batchCovered:
                CellsContainer.RenderSome(batchCovered.Cells);
                break;
            case GridOutcome.FlagToggled flagToggled:
                CellsContainer.Render(flagToggled.CellOutcome);
                break;
            case GridOutcome.ErrorsMarked errorsMarked:
                CellsContainer.RenderSome(errorsMarked.Cells);
                break;
            case GridOutcome.NothingHappens:
                break;
            default:
                throw new SwitchExpressionException();
        }
    }

    public void Paint(Grid grid)
    {
        foreach (var index in grid.Indices)
        {
            CellsContainer.CellAt(index).Paint(grid.InfoAt(index), grid.StateAt(index));
        }
    }

    void OnCursorLocationChanged(CursorLocation cursorLocation) => Cursor.ShowAt(cursorLocation);
}
