using Snek.SourceGen;

namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 光标移动方向。无载荷的标签集 → <see cref="ClosedEnumAttribute"/> 生成 closed hierarchy：
/// case 类型 <c>CursorDirectionUp</c> 用于 pattern matching（switch 编译期穷尽），
/// 单例属性 <c>CursorDirection.Up</c> 用于构造（无 <c>new</c> 噪音）。
/// 绝对定位设备（鼠标）永远用不到它：方向只在"相对移动"这条路径上存在。
/// </summary>
[ClosedEnum("Up", "Down", "Left", "Right")]
public closed partial record CursorDirection;

public static class CursorDirectionExtensions
{
    extension(CursorDirection direction)
    {
        /// <summary>(行增量, 列增量)。i 是行（Y 向下），j 是列（X 向右）。</summary>
        public (int DeltaI, int DeltaJ) Delta => direction switch
        {
            CursorDirectionUp => (-1, 0),
            CursorDirectionDown => (1, 0),
            CursorDirectionLeft => (0, -1),
            CursorDirectionRight => (0, 1),
        };
    }
}
