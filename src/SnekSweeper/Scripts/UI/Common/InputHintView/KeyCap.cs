using SnekSweeper.Widgets;

namespace SnekSweeper.UI.Common.InputHintView;

/// <summary>
/// 一个键帽：PanelContainer + StyleBoxFlat 画底，中间放按键字符。
/// 只有文本，没有贴图 —— 键盘提示全靠它。
/// </summary>
[SceneTree]
public partial class KeyCap : PanelContainer, ISceneScript
{
    public void SetText(string keyText) => _.Label.Text = keyText;
}
