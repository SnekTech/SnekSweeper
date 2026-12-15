namespace SnekSweeper.InputSystem;

/// <summary>
/// 输入 action 名字的唯一清单。<b>代码是真相源</b>，不是 <c>project.godot</c> 的 <c>[input]</c> 段——
/// 事件绑定由 <see cref="InputMapInstaller"/> 在启动时写进 <see cref="InputMap"/>。
/// <para>
/// 这样做的代价：编辑器里的 Input Map 面板不再是配置入口。收益：配置可 diff、可版本化，
/// 将来做 remap 只是"用另一张表重建一遍"。
/// </para>
/// </summary>
public static class InputActions
{
    // 指针（绝对定位设备）
    public static readonly StringName Primary = "primary";
    public static readonly StringName Secondary = "secondary";

    /// <summary>暂时没有消费方，保留是为了和旧 project.godot 行为对齐。</summary>
    public static readonly StringName Restart = "restart";

    // 光标导航（相对定位设备）
    public static readonly StringName CursorUp = "cursor_up";
    public static readonly StringName CursorDown = "cursor_down";
    public static readonly StringName CursorLeft = "cursor_left";
    public static readonly StringName CursorRight = "cursor_right";

    // 网格意图
    public static readonly StringName Reveal = "reveal";
    public static readonly StringName Flag = "flag";
    public static readonly StringName Chord = "chord";

    // 菜单导航（与 cursor_* 刻意分开：语义不同，remap 时要能独立改）
    public static readonly StringName MenuUp = "menu_up";
    public static readonly StringName MenuDown = "menu_down";
    public static readonly StringName MenuConfirm = "menu_confirm";
}
