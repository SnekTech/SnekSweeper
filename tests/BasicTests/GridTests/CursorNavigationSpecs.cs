using AwesomeAssertions;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace BasicTests.GridTests;

/// <summary>
/// 相对定位（手柄 / 方向键）的语义锁。核心不变式：第一次指向立刻走一步、同一方向按住按节奏重复、
/// 换方向算一次新输入、撞墙钳制不越界、锁定期导航器不生效但位置同步到锁定格（解锁后从那里继续）。
/// <para>
/// 注意 <see cref="NavigationEvent.PointAt"/> 是幂等的：适配层每帧都发同一个方向是正常用法，
/// 所以"时间推进"在测试里表现为"重复发同一个 PointAt，只是 Now 变大"。
/// </para>
/// </summary>
public class CursorNavigationSpecs
{
    static readonly GridSize Size = new(3, 4); // 3 行 4 列

    static readonly RepeatTiming Timing = new(InitialDelaySeconds: 0.4, IntervalSeconds: 0.1);

    static readonly CursorPolicy Free = new CursorPolicy.Free();

    static CursorNavigator StartAt(GridIndex index) => CursorNavigator.Initial(Size, index);

    static CursorNavigator PointAt(CursorNavigator navigator, CursorDirection direction, double now) =>
        navigator.Step(new NavigationEvent.PointAt(direction, now), Free, Timing);

    static CursorNavigator Neutral(CursorNavigator navigator) =>
        navigator.Step(new NavigationEvent.Neutral(), Free, Timing);

    [Test]
    public void initial_keeps_the_given_index()
    {
        var navigator = StartAt(new GridIndex(1, 2));

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void first_point_moves_one_cell_and_starts_holding()
    {
        var navigator = PointAt(StartAt(new GridIndex(1, 1)), CursorDirection.Right, now: 0);

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 0.4));
    }

    [Test]
    public void each_direction_moves_on_its_own_axis()
    {
        var start = StartAt(new GridIndex(1, 1));

        PointAt(start, CursorDirection.Up, 0).Index.Should().Be(new GridIndex(0, 1));
        PointAt(start, CursorDirection.Down, 0).Index.Should().Be(new GridIndex(2, 1));
        PointAt(start, CursorDirection.Left, 0).Index.Should().Be(new GridIndex(1, 0));
        PointAt(start, CursorDirection.Right, 0).Index.Should().Be(new GridIndex(1, 2));
    }

    [Test]
    public void first_point_clamps_at_every_edge()
    {
        // 行 0..2（i），列 0..3（j）
        PointAt(StartAt(new GridIndex(0, 1)), CursorDirection.Up, 0).Index.Should().Be(new GridIndex(0, 1));
        PointAt(StartAt(new GridIndex(2, 1)), CursorDirection.Down, 0).Index.Should().Be(new GridIndex(2, 1));
        PointAt(StartAt(new GridIndex(1, 0)), CursorDirection.Left, 0).Index.Should().Be(new GridIndex(1, 0));
        PointAt(StartAt(new GridIndex(1, 3)), CursorDirection.Right, 0).Index.Should().Be(new GridIndex(1, 3));
    }

    [Test]
    public void repeating_the_same_direction_before_the_deadline_does_not_move()
    {
        var navigator = PointAt(StartAt(new GridIndex(0, 0)), CursorDirection.Right, now: 0);

        var stillWaiting = PointAt(navigator, CursorDirection.Right, now: 0.39);

        stillWaiting.Index.Should().Be(new GridIndex(0, 1));
        stillWaiting.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 0.4));
    }

    [Test]
    public void repeating_the_same_direction_at_the_deadline_moves_by_interval()
    {
        var navigator = PointAt(StartAt(new GridIndex(0, 0)), CursorDirection.Right, now: 0);

        var once = PointAt(navigator, CursorDirection.Right, now: Timing.InitialDelaySeconds);

        once.Index.Should().Be(new GridIndex(0, 2));
        once.Hold.Should().Be(new RepeatHold.Held(
            CursorDirection.Right,
            NextFireAt: Timing.InitialDelaySeconds + Timing.IntervalSeconds));
    }

    [Test]
    public void holding_against_the_wall_keeps_the_cell()
    {
        var navigator = PointAt(StartAt(new GridIndex(1, 3)), CursorDirection.Right, now: 0);

        var repeated = PointAt(navigator, CursorDirection.Right, now: 10);

        repeated.Index.Should().Be(new GridIndex(1, 3));
    }

    /// <summary>换方向不算"同一按住的重复"，而是立刻走一步并重新开始首次延迟。</summary>
    [Test]
    public void changing_direction_moves_immediately_and_restarts_the_delay()
    {
        var navigator = PointAt(StartAt(new GridIndex(0, 0)), CursorDirection.Right, now: 0);

        var turned = PointAt(navigator, CursorDirection.Down, now: 0.1);

        turned.Index.Should().Be(new GridIndex(1, 1));
        turned.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Down, NextFireAt: 0.5));
    }

    /// <summary>松开再按算新的一次输入：即使中间过了很久，也只走一步。</summary>
    [Test]
    public void neutral_then_pointing_again_is_a_fresh_input()
    {
        var navigator = PointAt(StartAt(new GridIndex(0, 0)), CursorDirection.Right, now: 0);

        var again = PointAt(Neutral(navigator), CursorDirection.Right, now: 10);

        again.Index.Should().Be(new GridIndex(0, 2));
        again.Hold.Should().Be(new RepeatHold.Held(CursorDirection.Right, NextFireAt: 10.4));
    }

    [Test]
    public void place_at_resets_the_hold()
    {
        var navigator = PointAt(StartAt(new GridIndex(0, 0)), CursorDirection.Right, now: 0);

        var placed = navigator.Step(new NavigationEvent.PlaceAt(new GridIndex(2, 3)), Free, Timing);

        placed.Index.Should().Be(new GridIndex(2, 3));
        placed.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    /// <summary>锁定期：导航器不生效，位置同步到锁定格——这正是解锁后"从锁定格继续"的来源。</summary>
    [Test]
    public void locked_policy_pins_the_index_and_ignores_pointing()
    {
        var lockedCell = new GridIndex(2, 2);
        var policy = new CursorPolicy.LockedTo(lockedCell);
        var start = StartAt(new GridIndex(0, 0));

        var pointed = start.Step(new NavigationEvent.PointAt(CursorDirection.Right, 0), policy, Timing);
        var later = pointed.Step(new NavigationEvent.PointAt(CursorDirection.Right, 10), policy, Timing);

        pointed.Index.Should().Be(lockedCell);
        pointed.Hold.Should().BeOfType<RepeatHold.Idle>();
        later.Index.Should().Be(lockedCell);
    }

    [Test]
    public void unlocking_continues_from_the_locked_cell()
    {
        var lockedCell = new GridIndex(1, 1);
        var navigator = StartAt(new GridIndex(0, 0))
            .Step(new NavigationEvent.PointAt(CursorDirection.Right, 0), new CursorPolicy.LockedTo(lockedCell), Timing)
            .Step(new NavigationEvent.PointAt(CursorDirection.Right, 1), Free, Timing);

        navigator.Index.Should().Be(new GridIndex(1, 2));
    }
}
