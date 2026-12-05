using GodotTask;
using SnekSweeperCore.LevelManagement;

namespace SnekSweeper.UI.Level.Popup;

/// <summary>
/// 弹窗层。
/// <para>
/// <c>InputMask</c> 是一个<b>全屏透明</b>的点击拦截层：<c>ColorRect</c>，<c>color</c> 的 alpha 为 0，
/// 不做任何视觉遮罩；拦截能力来自 <see cref="Control.MouseFilterEnum.Stop"/>（<c>ColorRect</c> 的默认值，
/// 所以在场景文件里看不到这一项 —— <b>不要把它改成 Ignore</b>）。
/// 它只负责挡住<b>下层 HUD 控件</b>的鼠标事件（比如弹窗期间误点 BackToMain / Undo）。
/// </para>
/// <para>
/// 与"游戏输入闸门"不重叠：棋盘和光标由 <c>GridSession.AcceptsInput</c> →
/// <c>IHumbleGrid.SetInputEnabled</c> 关闭，这里只管 GUI。
/// </para>
/// </summary>
[SceneTree]
public partial class PopupLayer : CanvasLayer
{
    public async GDTask<PopupChoiceOnWin> ShowAndGetChoiceOnWinAsync(CancellationToken ct = default)
    {
        InputMask.Visible = true;
        var choice = await WinPopup.ShowAndGetChoiceAsync(PopupTargetMarker.GlobalPosition, ct);
        InputMask.Visible = false;
        return choice;
    }

    public async GDTask<PopupChoiceOnLose> ShowAndGetChoiceOnLoseAsync(CancellationToken ct = default)
    {
        InputMask.Visible = true;
        var choice = await LosePopup.ShowAndGetChoiceAsync(PopupTargetMarker.GlobalPosition, ct);
        InputMask.Visible = false;
        return choice;
    }

    public void Reset()
    {
        InputMask.Visible = false;
        WinPopup.Hide();
        LosePopup.Hide();
    }
}
