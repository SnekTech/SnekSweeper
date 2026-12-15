namespace SnekSweeper.InputSystem;

/// <summary>
/// 把 <see cref="InputActions"/> 里声明的 action 与设备事件写进 <see cref="InputMap"/>。
/// 必须在任何查询（<c>Input.IsActionPressed</c> / <c>Input.GetVector</c> 等）之前调用一次：
/// 由 autoload <see cref="Autoloads.InputMapDriver"/> 的 <c>_EnterTree</c> 负责，早于所有场景节点。
/// </summary>
public static class InputMapInstaller
{
    /// <summary>按键类 action 的死区。按钮的强度只有 0/1，这个值实际不参与判定。</summary>
    const float ButtonDeadzone = 0.5f;

    /// <summary>
    /// 方向轴 action 的死区设为 0：死区与滞回<b>只归 <c>CursorFeel</c> 管</b>。
    /// 这里若再缩放一遍轴值，同一个手感就会被两处参数叠加，
    /// 域里调的 0.5 和实际感受到的阈值对不上。
    /// </summary>
    const float AxisDeadzone = 0f;

    public static void Install()
    {
        InstallPointer();
        InstallNavigation();
        InstallGridActions();
        InstallMenu();
    }

    static void InstallPointer()
    {
        Register(ButtonDeadzone, InputActions.Primary,
            new InputEventMouseButton { ButtonIndex = MouseButton.Left });

        Register(ButtonDeadzone, InputActions.Secondary,
            new InputEventMouseButton { ButtonIndex = MouseButton.Right });

        Register(ButtonDeadzone, InputActions.Restart,
            new InputEventKey { PhysicalKeycode = Key.R });
    }

    /// <summary>方向键 / DPad / 左摇杆三套输入都映射到同一组 action，适配层只认 action。</summary>
    static void InstallNavigation()
    {
        Register(AxisDeadzone, InputActions.CursorUp,
            new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = -1f },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp },
            new InputEventKey { PhysicalKeycode = Key.Up });

        Register(AxisDeadzone, InputActions.CursorDown,
            new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = 1f },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown },
            new InputEventKey { PhysicalKeycode = Key.Down });

        Register(AxisDeadzone, InputActions.CursorLeft,
            new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = -1f },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadLeft },
            new InputEventKey { PhysicalKeycode = Key.Left });

        Register(AxisDeadzone, InputActions.CursorRight,
            new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = 1f },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadRight },
            new InputEventKey { PhysicalKeycode = Key.Right });
    }

    static void InstallGridActions()
    {
        // Godot 的 JoyButton 用 Xbox 命名，但标准映射按"位置"对应：
        // X = 西(左)、B = 东(右)、Y = 北(上)、A = 南(下)。HUD 提示就是按位置写的。
        Register(ButtonDeadzone, InputActions.Reveal,
            new InputEventJoypadButton { ButtonIndex = JoyButton.X });

        Register(ButtonDeadzone, InputActions.Flag,
            new InputEventJoypadButton { ButtonIndex = JoyButton.B });

        Register(ButtonDeadzone, InputActions.Chord,
            new InputEventJoypadButton { ButtonIndex = JoyButton.Y });
    }

    /// <summary>
    /// 菜单导航。左摇杆<b>不</b>注册在这里：模拟轴需要"进入 / 退出两个阈值"的滞回，
    /// 而 action 只有一个死区，表达不了 —— 所以摇杆由菜单的输入适配层直连处理。
    /// </summary>
    static void InstallMenu()
    {
        Register(ButtonDeadzone, InputActions.MenuUp,
            new InputEventKey { PhysicalKeycode = Key.Up },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadUp });

        Register(ButtonDeadzone, InputActions.MenuDown,
            new InputEventKey { PhysicalKeycode = Key.Down },
            new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown });

        Register(ButtonDeadzone, InputActions.MenuConfirm,
            new InputEventKey { PhysicalKeycode = Key.Enter },
            new InputEventKey { PhysicalKeycode = Key.KpEnter },
            new InputEventJoypadButton { ButtonIndex = JoyButton.A });
    }

    /// <summary>
    /// 先清后建：不依赖 <c>project.godot</c> 里是否还残留同名 action（<c>AddAction</c> 遇重名会报错）。
    /// 将来做 remap 时，换一张事件表再跑一遍这个函数即可。
    /// </summary>
    static void Register(float deadzone, StringName action, params InputEvent[] events)
    {
        if (InputMap.HasAction(action)) InputMap.EraseAction(action);

        InputMap.AddAction(action, deadzone);

        foreach (var @event in events) InputMap.ActionAddEvent(action, @event);
    }
}
