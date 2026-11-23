using AwesomeAssertions;
using SnekSweeperCore.GridSystem;
using SnekSweeperCore.GridSystem.CursorManagement;

namespace BasicTests.GridTests;

public class CursorStateSpecs
{
    static readonly GridIndex Cell1 = new(1, 1);
    static readonly GridIndex Cell2 = new(2, 2);

    static readonly CursorLocation OnCell1 = new CursorLocation.OnGrid(Cell1);
    static readonly CursorLocation OnCell2 = new CursorLocation.OnGrid(Cell2);
    static readonly CursorLocation Outside = new CursorLocation.OffGrid();

    [Test]
    public void free_policy_shows_at_the_given_cell()
    {
        var state = CursorState.From(new CursorPolicy.Free(), OnCell1);

        state.Should().Be(new CursorState.Free(Cell1));
    }

    [Test]
    public void free_policy_hides_when_the_cursor_is_off_grid()
    {
        var state = CursorState.From(new CursorPolicy.Free(), Outside);

        state.Should().Be(new CursorState.Hidden());
    }

    [Test]
    public void locked_policy_ignores_the_pointer()
    {
        var stateWhenChangeIndex = CursorState.From(new CursorPolicy.LockedTo(Cell1), OnCell2);
        var stateWhenOutside = CursorState.From(new CursorPolicy.LockedTo(Cell1), Outside);

        stateWhenChangeIndex.Should().Be(new CursorState.Locked(Cell1));
        stateWhenOutside.Should().Be(new CursorState.Locked(Cell1));
    }
}
