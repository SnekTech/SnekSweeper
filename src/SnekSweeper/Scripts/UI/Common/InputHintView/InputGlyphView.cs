using GodotGadgets.Extensions;
using GodotGadgets.InputProcessing;
using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

[SceneTree]
public partial class InputGlyphView : HBoxContainer
{
    AnimatedSprite2D? _animatedGlyph;

    public void Show(InputGlyph glyph)
    {
        ClearAnimatedGlyph();
        HideIcon();
        HideKeyCaps();

        switch (glyph)
        {
            case InputGlyph.Icon icon:
                ShowIcon(icon.Texture);
                break;

            case InputGlyph.AnimatedIcon animatedIcon:
                ShowAnimatedGlyph(animatedIcon.Scene);
                break;

            case InputGlyph.KeyCaps keyCaps:
                ShowKeyCaps(keyCaps.Keys);
                break;
        }
    }

    void ShowIcon(Texture2D texture)
    {
        Icon.Texture = texture;
        Icon.Show();
    }

    void ShowAnimatedGlyph(PackedScene scene)
    {
        var instance = scene.Instantiate();
        if (instance is not AnimatedSprite2D animatedGlyph)
        {
            GD.PushError($"the root node of {scene.ResourcePath} must be of type {nameof(AnimatedSprite2D)}");
            instance.QueueFree();
            return;
        }

        IconSlot.AddChild(animatedGlyph);
        _animatedGlyph = animatedGlyph;
    }

    void ShowKeyCaps(IReadOnlyList<string> keys)
    {
        foreach (var key in keys)
        {
            var keyCap = KeyCap.InstantiateOnParent(KeyCaps);
            keyCap.SetText(key);
        }

        KeyCaps.Show();
    }

    void HideIcon()
    {
        Icon.Texture = null;
        Icon.Hide();
    }

    void ClearAnimatedGlyph()
    {
        if (_animatedGlyph is null) return;

        IconSlot.RemoveChild(_animatedGlyph);
        _animatedGlyph.QueueFree();
        _animatedGlyph = null;
    }

    void HideKeyCaps()
    {
        KeyCaps.ClearChildren();
        KeyCaps.Hide();
    }
}
