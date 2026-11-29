namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 光标移动方向。无载荷的标签集 → <c>union</c>（与 <c>GamepadFaceButton</c> 同风格）。
/// 绝对定位设备（鼠标）永远用不到它：方向只在"相对移动"这条路径上存在。
/// </summary>
public closed record CursorDirection
{
    public static CursorDirection Up { get; } = new CursorDirectionUp();
    public static CursorDirection Down { get; } = new CursorDirectionDown();
    public static CursorDirection Left { get; } = new CursorDirectionLeft();
    public static CursorDirection Right { get; } = new CursorDirectionRight();
}

public sealed record CursorDirectionUp : CursorDirection;
public sealed record CursorDirectionDown : CursorDirection;
public sealed record CursorDirectionLeft : CursorDirection;
public sealed record CursorDirectionRight : CursorDirection;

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