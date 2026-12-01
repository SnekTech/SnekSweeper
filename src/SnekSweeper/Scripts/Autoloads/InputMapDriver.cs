using SnekSweeper.InputSystem;

namespace SnekSweeper.Autoloads;

/// <summary>
/// 在场景树的最早期把代码定义的输入映射装进 <see cref="InputMap"/>。
/// 必须是 autoload 且排在其它会查询输入的 autoload 之前。
/// </summary>
public partial class InputMapDriver : Node
{
    public override void _EnterTree() => InputMapInstaller.Install();
}
