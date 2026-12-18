using GodotGadgets.Extensions;
using GodotGadgets.InputProcessing;
using SnekSweeper.Autoloads;
using SnekSweeper.CustomResources;
using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

/// <summary>
/// 可复用的输入提示组件：订阅设备切换，把场景交来的 <see cref="InputHintTable"/>
/// 解析成一块块提示条。场景只需要挂一个实例，然后 <see cref="Init"/> 传自己的表。
/// </summary>
[SceneTree]
public partial class InputHintView : HBoxContainer
{
    [Export]
    GamepadGlyphCatalog _gamepadGlyphCatalog = null!;

    InputHintTable? _table;

    public override void _EnterTree() => DeviceDetectorDriver.Detector.DeviceChanged += OnDeviceChanged;

    public override void _ExitTree() => DeviceDetectorDriver.Detector.DeviceChanged -= OnDeviceChanged;

    public void Init(InputHintTable table)
    {
        _table = table;
        Refresh(DeviceDetectorDriver.Detector.Current);
    }

    void OnDeviceChanged(InputDevice previous, InputDevice detected) => Refresh(detected);

    void Refresh(InputDevice device)
    {
        if (_table is null) return;

        var hints = InputHintResolver.Resolve(_table, device, _gamepadGlyphCatalog);
        ShowHints(hints);
    }

    void ShowHints(IReadOnlyList<InputHint> hints)
    {
        this.ClearChildren();

        foreach (var inputHint in hints)
        {
            var segment = InputHintSegment.InstantiateOnParent(this);
            segment.ShowHint(inputHint);
        }
    }
}
