using AwesomeAssertions;
using SnekGameDevKit.ScrollMenu;

namespace BasicTests.ScrollMenuTests;

/// <summary>
/// 轴边沿的语义锁。核心不变式：同一方向只产出一次；带内保持按住；掉出退出阈值才松开；
/// 反向越过对面的进入阈值 → 直接切方向；反向落回滞回带内 → 视为松开。
/// </summary>
public class AxisEdgeSpecs
{
    [Test]
    public void crossing_the_enter_threshold_produces_the_direction_once()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.6f).Should().Be(1);
        edge.Next(0.9f).Should().Be(0);   // 继续推不算新的一次
        edge.Next(1.0f).Should().Be(0);
    }

    [Test]
    public void staying_inside_the_band_keeps_holding()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.6f).Should().Be(1);
        edge.Next(0.4f).Should().Be(0);   // 0.35 <= 0.4 < 0.5：滞回带内，仍按住
        edge.Next(0.6f).Should().Be(0);   // 回到外侧也不算新的一次
    }

    [Test]
    public void dropping_below_the_exit_threshold_releases()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.6f).Should().Be(1);
        edge.Next(0.3f).Should().Be(0);   // 松开，不产生意图
        edge.Next(0.45f).Should().Be(0);  // 没越过进入阈值，不重新触发
        edge.Next(0.6f).Should().Be(1);   // 重新过阈值才算新的一次
    }

    [Test]
    public void reversing_direction_switches_immediately()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.6f).Should().Be(1);
        edge.Next(-0.6f).Should().Be(-1);
        edge.Next(-0.6f).Should().Be(0);
    }

    [Test]
    public void reversing_below_the_exit_threshold_releases()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.6f).Should().Be(1);
        edge.Next(-0.3f).Should().Be(0);   // |−0.3| < 0.35：松开，但没越过负向进入阈值，不产生意图
        edge.Next(0.6f).Should().Be(1);    // 已经松开 → 再推正向算新的一次；没松开的话这里会是 0
    }

    [Test]
    public void value_exactly_at_the_enter_threshold_does_not_trigger()
    {
        var edge = new AxisEdge(enterThreshold: 0.5f, exitThreshold: 0.35f);

        edge.Next(0.5f).Should().Be(0);
        edge.Next(0.51f).Should().Be(1);
    }

    [Test]
    public void invalid_thresholds_throw()
    {
        var reversed = () => new AxisEdge(enterThreshold: 0.3f, exitThreshold: 0.5f);
        var negativeExit = () => new AxisEdge(enterThreshold: 0.5f, exitThreshold: -0.1f);

        reversed.Should().Throw<ArgumentOutOfRangeException>();
        negativeExit.Should().Throw<ArgumentOutOfRangeException>();
    }
}
