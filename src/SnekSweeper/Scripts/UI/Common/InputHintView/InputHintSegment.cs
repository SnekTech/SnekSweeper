using GodotGadgets.InputProcessing;
using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

[SceneTree]
public partial class InputHintSegment : HBoxContainer, ISceneScript
{
    public void ShowHint(InputHint hint)
    {
        _.Glyph.Show(hint.Glyph);
        _.Label.Text = hint.Label;
    }
}
