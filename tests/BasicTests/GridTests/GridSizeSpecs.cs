using AwesomeAssertions;
using SnekSweeperCore.GridSystem;

namespace BasicTests.GridTests;

public class GridSizeSpecs
{
    [Test]
    public void center_of_an_odd_grid_is_the_middle_cell()
    {
        new GridSize(3, 3).Center.Should().Be(new GridIndex(1, 1));
        new GridSize(9, 9).Center.Should().Be(new GridIndex(4, 4));
    }

    /// <summary>偶数尺寸没有"正中"那一格，取偏右下的一半（与整数除法一致，别让它看起来像随机的）。</summary>
    [Test]
    public void center_of_an_even_grid_leans_down_right()
    {
        new GridSize(4, 6).Center.Should().Be(new GridIndex(2, 3));
    }

    [Test]
    public void center_is_always_within_the_grid()
    {
        foreach (var rows in new[] { 1, 2, 5, 16, 30 })
        {
            foreach (var columns in new[] { 1, 3, 8, 24 })
            {
                var size = new GridSize(rows, columns);

                size.Center.IsWithin(size).Should().BeTrue($"{rows}x{columns} 的中心必须在网格内");
            }
        }
    }
}
