using GodotGadgets.Extensions;
using GodotGadgets.InputProcessing;
using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

/// <summary>
/// 一条提示：图标区 + 说明文字。图标区两种形态（贴图 / 键帽组）由
/// <see cref="InputHint"/> 的 closed DU 决定，switch 穷尽。
/// </summary>
[SceneTree]
public partial class InputHintSegment : HBoxContainer, ISceneScript
{
    public void ShowHint(InputHint hint)
    {
        switch (hint)
        {
            case InputHint.Glyph(var texture, var label):
                ShowGlyph(texture);
                _.Label.Text = label;
                break;

            case InputHint.KeyCap(var keys, var label):
                ShowKeyCaps(keys);
                _.Label.Text = label;
                break;
        }
    }

    void ShowGlyph(Texture2D texture)
    {
        _.Glyph.Texture = texture;
        _.Glyph.Show();

        _.KeyCaps.ClearChildren();
        _.KeyCaps.Hide();
    }

    void ShowKeyCaps(IReadOnlyList<string> keys)
    {
        _.Glyph.Texture = null;
        _.Glyph.Hide();

        _.KeyCaps.ClearChildren();
        foreach (var key in keys)
        {
            var keyCap = KeyCap.InstantiateOnParent(_.KeyCaps);
            keyCap.SetText(key);
        }
        _.KeyCaps.Show();
    }
}
