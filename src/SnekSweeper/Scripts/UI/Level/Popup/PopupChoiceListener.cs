using GodotTask;

namespace SnekSweeper.UI.Level.Popup;

public class PopupChoiceListener<T>
{
    /// <summary>
    /// 一次弹窗 = 一次选择。<see cref="GDTaskCompletionSource{T}"/> 是一次性的，
    /// 所以每次弹窗前都要换一个新的 —— 否则复用同一个弹窗节点时，
    /// 第二次 <see cref="GetChoiceAsync"/> 会直接拿到上一次的答案。
    /// </summary>
    GDTaskCompletionSource<T> _tcs = new();

    readonly Dictionary<Button, Action> _handlerCache = [];

    public PopupChoiceListener(List<ButtonAndValue<T>> buttonConfigs)
    {
        foreach (var (button, value) in buttonConfigs)
        {
            _handlerCache.Add(button, () => _tcs.TrySetResult(value));
        }
    }

    /// <summary>
    /// 开始一次新的选择。<b>必须在弹窗展示之前调用</b>：
    /// 弹窗在滑入动画期间就已经可见可点（<c>SlideInAsync</c> 第一行就 Show），
    /// 晚于那一刻重置会把这段时间里的按键静默丢弃。
    /// </summary>
    public void Reset() => _tcs = new();

    public GDTask<T> GetChoiceAsync(CancellationToken cancellationToken = default)
    {
        CancellationTokenRegistration ctr = default;
        if (cancellationToken.CanBeCanceled)
        {
            ctr = cancellationToken.Register(() =>
            {
                _tcs.TrySetCanceled(cancellationToken);
            });
        }

        _tcs.Task.ContinueWith(() => ctr.Dispose());
        
        return _tcs.Task;
    }

    public void RegisterButtonListeners()
    {
        foreach (var (button, handler) in _handlerCache)
        {
            button.Pressed += handler;
        }
    }

    public void UnregisterButtonListeners()
    {
        foreach (var (button, handler) in _handlerCache)
        {
            button.Pressed -= handler;
        }
    }
}

public readonly record struct ButtonAndValue<T>(Button ChoiceButton, T Value);

public static class ButtonAndValueExtensions
{
    extension(Button button)
    {
        public ButtonAndValue<T> CreateChoiceButton<T>(T value)
            => new(button, value);
    }
}
