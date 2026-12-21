using GodotGadgets.InputProcessing;
using GodotTask;
using SnekSweeper.Autoloads;
using SnekSweeper.UI.Common.InputHintView;
using SnekSweeper.Widgets;
using SnekSweeperCore.LevelManagement;

namespace SnekSweeper.UI.Level;

[SceneTree]
public partial class HUD : CanvasLayer, ISceneScript
{
    static DeviceDetector Detector => DeviceDetectorDriver.Detector;

    public override void _EnterTree()
    {
        Detector.DeviceChanged += OnDeviceChanged;
        UndoButton.Pressed += OnUndoPressed;
    }

    public override void _Ready()
    {
        UpdateDeviceText(Detector.Current);
        InputHintView.Init(HintTable);
    }

    public override void _ExitTree()
    {
        Detector.DeviceChanged -= OnDeviceChanged;
        UndoButton.Pressed -= OnUndoPressed;
    }

    public GDTask<PopupChoiceOnWin> ShowAndGetChoiceOnWinAsync(CancellationToken ct = default) =>
        _.PopupLayer.ShowAndGetChoiceOnWinAsync(ct);

    public GDTask<PopupChoiceOnLose> ShowAndGetChoiceOnLoseAsync(CancellationToken ct = default) =>
        _.PopupLayer.ShowAndGetChoiceOnLoseAsync(ct);

    void OnUndoPressed() => UndoRequested?.Invoke();

    void OnDeviceChanged(InputDevice previous, InputDevice detected) => UpdateDeviceText(detected);

    public event Action? UndoRequested;

    public void UpdateBombCount(int bombCount) => BombCountLabel.Text = $"{bombCount} bombs";
    public void UpdateFlagCount(int flagCount) => FlagCountLabel.Text = $"{flagCount} flags";
    public void IncreaseCombo() => ComboRankCard.IncreaseCombo();

    public void ResetForNewRun()
    {
        ComboRankCard.Reset();
        _.PopupLayer.Reset();
    }

    void UpdateDeviceText(InputDevice device)
    {
        var deviceName = device switch
        {
            InputDevice.Mouse or InputDevice.Keyboard => "keyboard / mouse",
            InputDevice.Gamepad { Brand: var brand } => $"gamepad ({BrandNameOf(brand)})",
            InputDevice.NoDevice => "-",
        };

        InputDeviceLabel.Text = $"device: {deviceName}";

        // 文本可能被省略号截断（见 HUD.tscn 的 clip_text），完整内容挂在 tooltip 上。
        InputDeviceLabel.TooltipText = InputDeviceLabel.Text;
    }

    /// <summary>
    /// 给玩家看的短设备名。<c>GamepadBrand</c> 是 union，直接插值会打出类型全名，所以必须穷尽映射一次。
    /// </summary>
    static string BrandNameOf(GamepadBrand brand) => brand switch
    {
        GamepadBrand.Xbox => "Xbox",
        GamepadBrand.PlayStation => "PlayStation",
        GamepadBrand.Nintendo => "Nintendo",
    };

    static readonly InputHintTable HintTable = new(
        Gamepad: glyphs =>
        [
            new InputHint(new InputGlyph.Icon(glyphs.Glyph(new GamepadFaceButton.West())), "Reveal"),
            new InputHint(new InputGlyph.Icon(glyphs.Glyph(new GamepadFaceButton.East())), "Flag"),
            new InputHint(new InputGlyph.Icon(glyphs.Glyph(new GamepadFaceButton.North())), "Chord"),
        ],
        Keyboard: [],
        Mouse: []);
}
