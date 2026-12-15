namespace SnekGameDevKit.ScrollMenu;

/// <summary>
/// 1D 轴的边沿检测。越过进入阈值产出一次方向，掉到退出阈值以下才算松开 ——
/// 两个阈值不同即滞回，防止摇杆停在临界点时让焦点来回跳。
/// <para>
/// 纯逻辑，不依赖 Godot：输入适配层把原始轴值喂进来，拿到的 -1/0/+1 再翻译成菜单意图。
/// </para>
/// </summary>
public sealed class AxisEdge(float enterThreshold = 0.5f, float exitThreshold = 0.35f)
{
    /// <summary>阈值是编程错误就直接炸：enter 必须大于 exit，且 exit 不能为负。</summary>
    readonly float _enter = enterThreshold > exitThreshold && exitThreshold >= 0
        ? enterThreshold
        : throw new ArgumentOutOfRangeException(nameof(enterThreshold),
            $"enterThreshold({enterThreshold}) 必须大于 exitThreshold({exitThreshold})，且 exitThreshold >= 0");

    readonly float _exit = exitThreshold;

    int _direction;

    /// <summary>
    /// 喂入当前轴值，返回 <c>-1 / 0 / +1</c>。
    /// 只在方向发生变化（从 0 变为非 0、或直接反向）时返回非 0；同一方向持续按住返回 0。
    /// </summary>
    public int Next(float value)
    {
        if (value > _enter) return Enter(1);
        if (value < -_enter) return Enter(-1);

        // 回到滞回带内：还没掉到退出阈值以下就仍算按住，不掉出方向
        if (MathF.Abs(value) < _exit) _direction = 0;

        return 0;
    }

    int Enter(int direction)
    {
        if (_direction == direction) return 0;

        _direction = direction;
        return direction;
    }
}
