using GodotGadgets.InputProcessing;
using SnekSweeper.CustomResources;

namespace SnekSweeper.UI.Common.InputHintView;

/// <summary>
/// 一个场景的输入提示表：三类设备各自的条目。空列表 = 该设备不显示提示。
/// <para>
/// 手柄条目的贴图随品牌而变，所以用工厂（拿到当前品牌的 glyph provider）延迟构造；
/// 键盘 / 鼠标条目与品牌无关，直接给值。
/// </para>
/// </summary>
public sealed record InputHintTable(
    Func<IGamepadGlyphProvider, IReadOnlyList<InputHint>> Gamepad,
    IReadOnlyList<InputHint> Keyboard,
    IReadOnlyList<InputHint> Mouse);

public static class InputHintResolver
{
    public static IReadOnlyList<InputHint> Resolve(InputHintTable table, InputDevice device, GamepadGlyphCatalog catalog) => device switch
    {
        InputDevice.Gamepad { Brand: var brand } => table.Gamepad(catalog.For(brand)),
        InputDevice.Keyboard => table.Keyboard,
        InputDevice.Mouse => table.Mouse,
        InputDevice.NoDevice => [],
    };
}

/// <summary>缺少贴图素材时的占位符：把 1x1 的 unit.png 放大成 16x16 方块。</summary>
public static class InputHintPlaceholder
{
    public static Texture2D Glyph { get; } = CreateGlyph();

    static Texture2D CreateGlyph()
    {
        const int glyphSize = 16;

        var image = ResourceLoader.Load<Texture2D>("res://Art/unit.png")!.GetImage();
        image.Resize(glyphSize, glyphSize, Image.Interpolation.Nearest);
        return ImageTexture.CreateFromImage(image);
    }
}
