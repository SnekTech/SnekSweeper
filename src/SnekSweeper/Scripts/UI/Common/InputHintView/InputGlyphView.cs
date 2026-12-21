using GodotGadgets.Extensions;
using GodotGadgets.InputProcessing;
using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

[SceneTree]
public partial class InputGlyphView : HBoxContainer
{
    public void Show(InputGlyph glyph)
    {
        switch (glyph)
        {
            case InputGlyph.Icon icon:
                ShowIcon(icon.Texture);
                break;
            case InputGlyph.KeyCaps keyCaps:
                ShowKeyCaps(keyCaps.Keys);
                break;
        }
    }

    void ShowIcon(Texture2D texture)
    {
        _.Icon.Texture = texture;
        _.Icon.Show();

        _.KeyCaps.ClearChildren();
        _.KeyCaps.Hide();
    }

    void ShowKeyCaps(IReadOnlyList<string> keys)
    {
        _.Icon.Texture = null;
        _.Icon.Hide();

        _.KeyCaps.ClearChildren();
        foreach (var key in keys)
        {
            var keyCap = KeyCap.InstantiateOnParent(_.KeyCaps);
            keyCap.SetText(key);
        }

        _.KeyCaps.Show();
    }
}
