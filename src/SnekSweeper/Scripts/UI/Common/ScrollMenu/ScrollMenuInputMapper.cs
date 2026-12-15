using SnekGameDevKit.ScrollMenu;
using SnekSweeper.InputSystem;

namespace SnekSweeper.UI.Common.ScrollMenu;

/// <summary>
/// 原始输入 → 菜单意图（<see cref="ScrollMenuInput"/>）。机械翻译，不做菜单决策；hit test 由外部注入。
/// <para>
/// 三类输入各自处理，因为它们的"形状"不同：
/// <list type="bullet">
/// <item><b>位置事件</b>（指针）：坐标在这里消化成"点到了哪一项"，域永远看不到像素。</item>
/// <item><b>连续值</b>（摇杆轴）：action 只有一个死区、表达不了滞回，所以走 <see cref="AxisEdge"/>。</item>
/// <item><b>离散信号</b>（键 / DPad / 面键）：走 <see cref="InputActions"/>，与关卡侧同一份配置。</item>
/// </list>
/// </para>
/// </summary>
public sealed class ScrollMenuInputMapper(Func<Vector2, IScrollMenuItem?> hitTest)
{
    readonly AxisEdge _stickEdge = new();

    public ScrollMenuInput? Map(InputEvent @event) => @event switch
    {
        // 位置事件：指针设备的语义是"坐标 + 动作"，没有 action 概念
        InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } =>
            new NavigateInput(NavigateDirection.Up),
        InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } =>
            new NavigateInput(NavigateDirection.Down),
        InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse => MapClick(mouse),

        // 连续值：滞回在适配层做（唯一需要状态的一条路径）
        InputEventJoypadMotion { Axis: JoyAxis.LeftY, AxisValue: var axisValue } => MapStick(axisValue),

        // 离散信号：先过滤键盘自动重复，否则按住方向键会连续滚菜单
        _ when @event.IsEcho() => null,
        _ when @event.IsActionPressed(InputActions.MenuUp) => new NavigateInput(NavigateDirection.Up),
        _ when @event.IsActionPressed(InputActions.MenuDown) => new NavigateInput(NavigateDirection.Down),
        _ when @event.IsActionPressed(InputActions.MenuConfirm) => new ConfirmInput(),
        _ => null,
    };

    ScrollMenuInput? MapClick(InputEventMouseButton mouse) =>
        hitTest(mouse.Position) is { } item ? new ClickInput(item) : null;

    ScrollMenuInput? MapStick(float axisValue) => _stickEdge.Next(axisValue) switch
    {
        > 0 => new NavigateInput(NavigateDirection.Down),   // 轴正方向 = 向下
        < 0 => new NavigateInput(NavigateDirection.Up),
        _ => null,
    };
}
