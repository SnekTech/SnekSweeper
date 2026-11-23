namespace SnekSweeperCore.GridSystem.CursorManagement;

/// <summary>
/// 光标在网格上的位置。这是光标域唯一的"货币"：绝对定位（鼠标）和相对定位（手柄）都以它收尾，
/// 所以它不提任何设备的名字。
/// <para>
/// "不在任何格上"是光标的一个正经状态（鼠标在网格外），不是"缺失的值" —— 所以它是 DU 而不是
/// <c>GridIndex?</c>。反过来，相对定位的产物永远落在格上，那条路径不会用到 <see cref="OffGrid"/>。
/// </para>
/// case 嵌在类型里，避免 <c>OnGrid</c> / <c>OffGrid</c> 这类很泛的名字污染 namespace
/// （与 <c>GridState.Input.Xxx</c> 同风格）。
/// </summary>
public closed record CursorLocation
{
    public sealed record OnGrid(GridIndex Index) : CursorLocation;

    public sealed record OffGrid : CursorLocation;
}
