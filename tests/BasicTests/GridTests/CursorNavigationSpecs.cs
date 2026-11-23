using AwesomeAssertions;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace BasicTests.GridTests;

/// <summary>
/// 相对定位（手柄 / 方向键）的语义锁。核心不变式：方向输入立刻走一步、按住按节奏重复、
/// 撞墙钳制不越界、锁定期导航器不生效但位置同步到锁定格（解锁后从那里继续）。
/// </summary>
public class CursorNavigationSpecs
{
    static readonly GridSize Size = new(3, 4); // 3 行 4 列

    static readonly RepeatTiming Timing = new(InitialDelaySeconds: 0.4, IntervalSeconds: 0.1);

    static readonly CursorPolicy Free = new CursorPolicy.Free();

    static CursorNavigator StartAt(GridIndex index) => CursorNavigator.Initial(Size, index);

    static CursorNavigator Steer(CursorNavigator navigator, CursorDirection direction, double now = 0) =>
        navigator.Step(new NavigationEvent.Steer(direction, now), Free, Timing);

    static CursorNavigator Tick(CursorNavigator navigator, double now) =>
        navigator.Step(new NavigationEvent.Tick(now), Free, Timing);

    static CursorNavigator Release(CursorNavigator navigator) =>
        navigator.Step(new NavigationEvent.Release(), Free, Timing);

    [Test]
    public void initial_keeps_the_given_index()
    {
        var navigator = StartAt(new GridIndex(1, 2));

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void steer_moves_one_cell_and_starts_holding()
    {
        var navigator = Steer(StartAt(new GridIndex(1, 1)), new CursorDirection.Right(), now: 0);

        navigator.Index.Should().Be(new GridIndex(1, 2));
        navigator.Hold.Should().Be(new RepeatHold.Held(new CursorDirection.Right(), NextFireAt: 0.4));
    }

    [Test]
    public void each_direction_moves_on_its_own_axis()
    {
        var start = StartAt(new GridIndex(1, 1));

        Steer(start, new CursorDirection.Up()).Index.Should().Be(new GridIndex(0, 1));
        Steer(start, new CursorDirection.Down()).Index.Should().Be(new GridIndex(2, 1));
        Steer(start, new CursorDirection.Left()).Index.Should().Be(new GridIndex(1, 0));
        Steer(start, new CursorDirection.Right()).Index.Should().Be(new GridIndex(1, 2));
    }

    [Test]
    public void steer_clamps_at_every_edge()
    {
        // 行 0..2（i），列 0..3（j）
        Steer(StartAt(new GridIndex(0, 1)), new CursorDirection.Up()).Index.Should().Be(new GridIndex(0, 1));
        Steer(StartAt(new GridIndex(2, 1)), new CursorDirection.Down()).Index.Should().Be(new GridIndex(2, 1));
        Steer(StartAt(new GridIndex(1, 0)), new CursorDirection.Left()).Index.Should().Be(new GridIndex(1, 0));
        Steer(StartAt(new GridIndex(1, 3)), new CursorDirection.Right()).Index.Should().Be(new GridIndex(1, 3));
    }

    [Test]
    public void tick_before_the_repeat_deadline_does_not_move()
    {
        var navigator = Steer(StartAt(new GridIndex(0, 0)), new CursorDirection.Right(), now: 0);

        var stillWaiting = Tick(navigator, now: 0.39);

        stillWaiting.Index.Should().Be(new GridIndex(0, 1));
        stillWaiting.Hold.Should().Be(new RepeatHold.Held(new CursorDirection.Right(), NextFireAt: 0.4));
    }

    [Test]
    public void tick_at_the_deadline_repeats_at_the_interval_pace()
    {
        var navigator = Steer(StartAt(new GridIndex(0, 0)), new CursorDirection.Right(), now: 0);

        var once = Tick(navigator, now: Timing.InitialDelaySeconds);

        once.Index.Should().Be(new GridIndex(0, 2));
        once.Hold.Should().Be(new RepeatHold.Held(new CursorDirection.Right(), NextFireAt: Timing.InitialDelaySeconds + Timing.IntervalSeconds));
    }

    [Test]
    public void holding_against_the_wall_keeps_the_cell()
    {
        var navigator = Steer(StartAt(new GridIndex(1, 3)), new CursorDirection.Right(), now: 0);

        var repeated = Tick(navigator, now: 10);

        repeated.Index.Should().Be(new GridIndex(1, 3));
    }

    [Test]
    public void release_stops_the_repeat()
    {
        var navigator = Steer(StartAt(new GridIndex(0, 0)), new CursorDirection.Right(), now: 0);

        var released = Tick(Release(navigator), now: 10);

        released.Index.Should().Be(new GridIndex(0, 1));
        released.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    [Test]
    public void place_at_resets_the_hold()
    {
        var navigator = Steer(StartAt(new GridIndex(0, 0)), new CursorDirection.Right(), now: 0);

        var placed = navigator.Step(new NavigationEvent.PlaceAt(new GridIndex(2, 3)), Free, Timing);

        placed.Index.Should().Be(new GridIndex(2, 3));
        placed.Hold.Should().BeOfType<RepeatHold.Idle>();
    }

    /// <summary>锁定期：导航器不生效，位置同步到锁定格——这正是解锁后"从锁定格继续"的来源。</summary>
    [Test]
    public void locked_policy_pins_the_index_and_ignores_steering()
    {
        var lockedCell = new GridIndex(2, 2);
        var policy = new CursorPolicy.LockedTo(lockedCell);
        var start = StartAt(new GridIndex(0, 0));

        var steered = start.Step(new NavigationEvent.Steer(new CursorDirection.Right(), 0), policy, Timing);
        var ticked = steered.Step(new NavigationEvent.Tick(10), policy, Timing);

        steered.Index.Should().Be(lockedCell);
        steered.Hold.Should().BeOfType<RepeatHold.Idle>();
        ticked.Index.Should().Be(lockedCell);
    }

    [Test]
    public void unlocking_continues_from_the_locked_cell()
    {
        var lockedCell = new GridIndex(1, 1);
        var navigator = StartAt(new GridIndex(0, 0))
            .Step(new NavigationEvent.Steer(new CursorDirection.Right(), 0), new CursorPolicy.LockedTo(lockedCell), Timing)
            .Step(new NavigationEvent.Steer(new CursorDirection.Right(), 1), Free, Timing);

        navigator.Index.Should().Be(new GridIndex(1, 2));
    }
}
