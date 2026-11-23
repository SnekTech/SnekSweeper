namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 光标移动方向。无载荷的标签集 → <c>union</c>（与 <c>GamepadFaceButton</c> 同风格）。
/// 绝对定位设备（鼠标）永远用不到它：方向只在"相对移动"这条路径上存在。
/// </summary>
public union CursorDirection(CursorDirection.Up, CursorDirection.Down, CursorDirection.Left, CursorDirection.Right)
{
    public readonly record struct Up;
    public readonly record struct Down;
    public readonly record struct Left;
    public readonly record struct Right;
}

public static class CursorDirectionExtensions
{
    extension(CursorDirection direction)
    {
        /// <summary>(行增量, 列增量)。i 是行（Y 向下），j 是列（X 向右）。</summary>
        public (int DeltaI, int DeltaJ) Delta => direction switch
        {
            CursorDirection.Up => (-1, 0),
            CursorDirection.Down => (1, 0),
            CursorDirection.Left => (0, -1),
            CursorDirection.Right => (0, 1),
        };
    }
}
