using AwesomeAssertions;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace BasicTests.GridTests;

/// <summary>
/// 相对定位（手柄 / 方向键）的语义锁。核心不变式：第一次越过进入阈值立刻走一步、
/// 同一方向按住按节奏重复、滞回带内保持按住、换方向算新输入、撞墙钳制不越界、
/// 锁定期导航器不生效但位置同步到锁定格（解锁后从那里继续）。
/// <para>
/// <see cref="NavigationEvent.Aim"/> 是连续的、幂等的：适配层每帧发一次同一个轴向量，
/// 所以"时间推进"在测试里表现为"重复发同一个 Aim，只是 Now 变大"。
/// </para>
/// </summary>
public class CursorNavigationSpecs
{
    static readonly GridSize Size = new(3, 4); // 3 行 4 列

    static readonly CursorFeel Feel = new(
        EnterThreshold: 0.5f,
        ExitThreshold: 0.35f,
        InitialDelaySeconds: 0.4,
        IntervalSeconds: 0.1);

    static readonly CursorPolicy Free = new CursorPolicy.Free();

    static CursorNavigator StartAt(GridIndex index) => CursorNavigator.Initial(Size, index);

    static CursorNavigator Aim(CursorNavigator navigator, float x, float y, double now) =>
        navigator.Step(new NavigationEvent.Aim(x, y, now), Free, Feel);

    /// 摇杆推满 = 强度 1。所有"正常输入"的用例都用它。
    static CursorNavigator PushRight(CursorNavigator navigator, double now) => Aim(navigator, 1f, 0f, now);

    [Test]
    public void initial_keeps_the_given_index()
    {
        var navigator = StartAt(new GridIndex(1, 2));

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void first_aim_moves_one_cell_and_starts_holding()
    {
        var navigator = PushRight(StartAt(new GridIndex(1, 1)), now: 0);

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 0.4));
    }

    [Test]
    public void each_direction_moves_on_its_own_axis()
    {
        var start = StartAt(new GridIndex(1, 1));

        Aim(start, 0f, -1f, 0).Index.Should().Be(new GridIndex(0, 1));   // 上
        Aim(start, 0f, 1f, 0).Index.Should().Be(new GridIndex(2, 1));    // 下
        Aim(start, -1f, 0f, 0).Index.Should().Be(new GridIndex(1, 0));   // 左
        Aim(start, 1f, 0f, 0).Index.Should().Be(new GridIndex(1, 2));    // 右
    }

    [Test]
    public void first_aim_clamps_at_every_edge()
    {
        // 行 0..2（i），列 0..3（j）
        Aim(StartAt(new GridIndex(0, 1)), 0f, -1f, 0).Index.Should().Be(new GridIndex(0, 1));
        Aim(StartAt(new GridIndex(2, 1)), 0f, 1f, 0).Index.Should().Be(new GridIndex(2, 1));
        Aim(StartAt(new GridIndex(1, 0)), -1f, 0f, 0).Index.Should().Be(new GridIndex(1, 0));
        Aim(StartAt(new GridIndex(1, 3)), 1f, 0f, 0).Index.Should().Be(new GridIndex(1, 3));
    }

    [Test]
    public void aim_below_the_enter_threshold_does_not_move()
    {
        var navigator = Aim(StartAt(new GridIndex(1, 1)), 0.49f, 0f, now: 0);

        navigator.Index.Should().Be(new GridIndex(1, 1));
        navigator.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void dominant_axis_decides_the_direction()
    {
        var start = StartAt(new GridIndex(1, 1));

        // 偏右的斜向 → 右
        Aim(start, 0.6f, -0.4f, 0).Index.Should().Be(new GridIndex(1, 2));
        // 偏下的斜向 → 下
        Aim(start, -0.4f, 0.6f, 0).Index.Should().Be(new GridIndex(2, 1));
    }

    [Test]
    public void repeating_the_same_direction_before_the_deadline_does_not_move()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var stillWaiting = PushRight(navigator, now: 0.39);

        stillWaiting.Index.Should().Be(new GridIndex(0, 1));
        stillWaiting.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 0.4));
    }

    [Test]
    public void repeating_the_same_direction_at_the_deadline_moves_by_interval()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var once = PushRight(navigator, now: Feel.InitialDelaySeconds);

        once.Index.Should().Be(new GridIndex(0, 2));
        once.Hold.Should().Be(new RepeatHold.Held(
            CursorDirection.Right,
            NextFireAt: Feel.InitialDelaySeconds + Feel.IntervalSeconds));
    }

    [Test]
    public void holding_against_the_wall_keeps_the_cell()
    {
        var navigator = PushRight(StartAt(new GridIndex(1, 3)), now: 0);

        var repeated = PushRight(navigator, now: 10);

        repeated.Index.Should().Be(new GridIndex(1, 3));
    }

    /// <summary>换方向不算"同一按住的重复"，而是立刻走一步并重新开始首次延迟。</summary>
    [Test]
    public void changing_direction_moves_immediately_and_restarts_the_delay()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var turned = Aim(navigator, 0f, 1f, now: 0.1);

        turned.Index.Should().Be(new GridIndex(1, 1));
        turned.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Down, NextFireAt: 0.5));
    }

    /// <summary>回中之后重新推 = 新的一次输入（即使中间过了很久，也只走一步）。</summary>
    [Test]
    public void returning_to_center_then_pushing_again_is_a_fresh_input()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var again = PushRight(Aim(navigator, 0f, 0f, now: 0.5), now: 10);

        again.Index.Should().Be(new GridIndex(0, 2));
        again.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 10.4));
    }

    /// <summary>滞回：还按着时用退出阈值，强度掉进 0.35~0.5 之间仍然算按住。</summary>
    [Test]
    public void dropping_into_the_hysteresis_band_keeps_holding()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var wobbling = Aim(navigator, 0.4f, 0f, now: 0.39);

        wobbling.Index.Should().Be(new GridIndex(0, 1));
        wobbling.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 0.4));
    }

    /// <summary>掉到退出阈值以下 = 松开；之后再回 0.4 不足以重新进入（要越过 0.5）。</summary>
    [Test]
    public void dropping_below_the_exit_threshold_releases_the_hold()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var released = Aim(navigator, 0.3f, 0f, now: 0.5);
        var notEnoughToReenter = Aim(released, 0.4f, 0f, now: 0.6);

        released.Hold.Should().BeOfType<RepeatHold.Idle>();
        notEnoughToReenter.Index.Should().Be(new GridIndex(0, 1));
        notEnoughToReenter.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void place_at_resets_the_hold()
    {
        var navigator = PushRight(StartAt(new GridIndex(0, 0)), now: 0);

        var placed = navigator.Step(new NavigationEvent.PlaceAt(new GridIndex(2, 3)), Free, Feel);

        placed.Index.Should().Be(new GridIndex(2, 3));
        placed.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    /// <summary>锁定期：导航器不生效，位置同步到锁定格——这正是解锁后"从锁定格继续"的来源。</summary>
    [Test]
    public void locked_policy_pins_the_index_and_ignores_aim()
    {
        var lockedCell = new GridIndex(2, 2);
        var policy = new CursorPolicy.LockedTo(lockedCell);
        var start = StartAt(new GridIndex(0, 0));

        var aimed = start.Step(new NavigationEvent.Aim(1f, 0f, 0), policy, Feel);
        var later = aimed.Step(new NavigationEvent.Aim(1f, 0f, 10), policy, Feel);

        aimed.Index.Should().Be(lockedCell);
        aimed.Hold.Should().BeOfType<RepeatHold.Idle>();
        later.Index.Should().Be(lockedCell);
    }

    [Test]
    public void unlocking_continues_from_the_locked_cell()
    {
        var lockedCell = new GridIndex(1, 1);
        var navigator = StartAt(new GridIndex(0, 0))
            .Step(new NavigationEvent.Aim(1f, 0f, 0), new CursorPolicy.LockedTo(lockedCell), Feel)
            .Step(new NavigationEvent.Aim(1f, 0f, 1), Free, Feel);

        navigator.Index.Should().Be(new GridIndex(1, 2));
    }
}
