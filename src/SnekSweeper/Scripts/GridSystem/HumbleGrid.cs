using System.Runtime.CompilerServices;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using GodotGadgets.InputProcessing;
using SnekSweeper.Autoloads;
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
        GamepadInputListener.CursorLocationChanged += OnCursorLocationChanged;
        GridInputListener.GridInputEmitted += OnGridInputEmitted;
        GamepadInputListener.GridInputEmitted += OnGridInputEmitted;
    }

    public override void _ExitTree()
    {
        GridInputListener.CursorLocationChanged -= OnCursorLocationChanged;
        GamepadInputListener.CursorLocationChanged -= OnCursorLocationChanged;
        GridInputListener.GridInputEmitted -= OnGridInputEmitted;
        GamepadInputListener.GridInputEmitted -= OnGridInputEmitted;
    }

    /// <summary>
    /// 合流后的玩家意图：调用方（<see cref="Levels.Level1"/>）只关心“玩家想干什么”，
    /// 不关心它来自鼠标还是手柄。
    /// </summary>
    public event Action<GridInput>? GridInputEmitted;

    public IHumbleCellCollection HumbleCellsContainer => CellsContainer;
    public IGridCursor GridCursor => Cursor;

    /// <summary>
    /// 光标策略的唯一入口。显示和导航必须拿到同一份：
    /// 否则锁定期会出现“光标画在锁定格、导航器 index 却能漂走”的分叉。
    /// </summary>
    public void SetCursorPolicy(CursorPolicy policy)
    {
        GridCursor.SetCursorPolicy(policy);
        GamepadInputListener.SetCursorPolicy(policy);
    }

    /// <summary>
    /// 整体输入闸门：结算 / 弹窗期间两个输入源一起停。
    /// 闸门状态由 <see cref="Levels.Level1"/> 从 <c>GridSession.AcceptsInput</c> 推导，不做成对开关。
    /// </summary>
    public void SetInputEnabled(bool enabled)
    {
        GridInputListener.SetEnabled(enabled);
        GamepadInputListener.SetEnabled(enabled);
    }

    public void Init(GridSize gridSize, GridSkin skin)
    {
        GridInputListener.Init(gridSize);
        GamepadInputListener.Init(gridSize, gridSize.Center);
        CellsContainer.InstantiateCells(gridSize, skin);
        InitCursorForCurrentDevice();
    }

    /// <summary>
    /// 开局是否直接露出光标，看“最后动过的是哪类设备”：
    /// 手柄 / 方向键是相对定位（光标总在格子上），鼠标不在网格内就没光标。
    /// 之后的接管不需要额外状态：“谁最后发事件谁说了算”。
    /// </summary>
    void InitCursorForCurrentDevice()
    {
        var usesRelativePointing = DeviceDetectorDriver.Detector.Current is InputDevice.Gamepad or InputDevice.Keyboard;

        GridCursor.ShowAt(usesRelativePointing
            ? new CursorLocation.OnGrid(GamepadInputListener.Cursor)
            : new CursorLocation.OffGrid());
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

    void OnGridInputEmitted(GridInput gridInput) => GridInputEmitted?.Invoke(gridInput);
}
