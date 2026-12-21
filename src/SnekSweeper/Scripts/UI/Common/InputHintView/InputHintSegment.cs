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
        _.Glyph.Show(hint.Glyph);
        _.Label.Text = hint.Label;
    }
}
