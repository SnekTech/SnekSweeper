using SnekSweeper.InputSystem;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace SnekSweeper.GridSystem;

/// <summary>
/// 相对定位设备（DPad / 左摇杆 / 方向键）→ <see cref="CursorNavigator"/> 的翻译层。
/// <para>
/// 这里只有两件事：<b>读设备</b>（轴向量、面键）和<b>转交</b>（调 <c>Step</c>、发事件）。
/// 死区、滞回、主轴选择、重复节奏、锁定期全在 Core 的纯函数里；
/// 光标怎么显示由 <see cref="HumbleGrid"/> 订阅事件后转给 <see cref="GridCursor"/>。
/// </para>
/// <para>
/// 与鼠标的 <c>GridInputListener</c> 平级，但用 <c>_Input</c> 而不是 <c>_UnhandledInput</c>：
/// 手柄按键不该被 UI 焦点吞掉，需要拦截时用 <see cref="SetEnabled"/> 显式关掉。
/// </para>
/// </summary>
public partial class GridGamepadInputListener : Node
{
    /// <summary>光标落点变了（换格）；表现层据此移动光标。</summary>
    public event Action<CursorLocation>? CursorLocationChanged;

    /// <summary>面键产生的网格意图。</summary>
    public event Action<GridInput>? GridInputEmitted;

    CursorNavigator _navigator;
    CursorPolicy _policy = new CursorPolicy.Free();
    CursorFeel _feel = CursorFeel.Default;
    double _now;

    /// <summary>当前光标所在格。表现层取初值 / 换设备接管时用它。</summary>
    public GridIndex Cursor => _navigator.Index;

    /// <summary>还没 <see cref="Init"/> 之前不听任何输入（此时也不知道网格多大）。</summary>
    public override void _EnterTree() => SetEnabled(false);

    /// <summary>
    /// 建图时由 <see cref="HumbleGrid"/> 把尺寸和起始格推下来，同时也是"开始工作"的开关。
    /// 必须在节点进入场景树之后调用。
    /// </summary>
    public void Init(GridSize size, GridIndex initialIndex)
    {
        _navigator = CursorNavigator.Initial(size, initialIndex);
        _now = 0;
        SetEnabled(true);
    }

    /// <summary>锁定期（首点锁定 / Retry）由策略决定位置，导航器会自动跟随。</summary>
    public void SetCursorPolicy(CursorPolicy policy) => _policy = policy;

    /// <summary>
    /// 开关直接映射到引擎的"是否在听"（<c>_Process</c> + <c>_Input</c>），不再另存一个 bool。
    /// 顺带解决了"暂停期间时间要不要走"：停掉 <c>_Process</c> 时间就冻结，
    /// 恢复时 <c>NextFireAt</c> 不会过期，也就不会补走一步。
    /// </summary>
    public void SetEnabled(bool enabled)
    {
        SetProcess(enabled);
        SetProcessInput(enabled);
    }

    public override void _Process(double delta)
    {
        _now += delta;

        // deadzone 显式传 0：轴值的阈值只归 CursorFeel 管，避免两处参数叠加。
        var axis = Input.GetVector(
            InputActions.CursorLeft, InputActions.CursorRight,
            InputActions.CursorUp, InputActions.CursorDown,
            deadzone: 0f);

        Move(new NavigationEvent.Aim(axis.X, axis.Y, _now));
    }

    public override void _Input(InputEvent @event)
    {
        var cursor = _navigator.Index;

        if (@event.IsActionPressed(InputActions.Reveal)) EmitGridInput(new RevealAt(cursor));
        else if (@event.IsActionPressed(InputActions.Flag)) EmitGridInput(new SwitchFlagAt(cursor));
        else if (@event.IsActionPressed(InputActions.Chord)) EmitGridInput(new ChordAt(cursor));
    }

    void Move(NavigationEvent @event)
    {
        var previous = _navigator.Index;
        _navigator = _navigator.Step(@event, _policy, _feel);

        if (_navigator.Index != previous)
            CursorLocationChanged?.Invoke(new CursorLocation.OnGrid(_navigator.Index));
    }

    void EmitGridInput(GridInput gridInput) => GridInputEmitted?.Invoke(gridInput);
}
