using Xunit;

namespace RepairMe.Tests;

public class TestingModeMetricsTests
{
    [Fact]
    public void A_cycle_starts_full_condition_and_empty_spiritbond()
    {
        var metrics = TestingModeMetrics.At(0);

        Assert.Equal(100f, metrics.Condition);
        Assert.Equal(1f, metrics.Spiritbond, 3);
    }

    [Fact]
    public void Halfway_through_a_cycle_condition_and_spiritbond_meet_near_half()
    {
        var metrics = TestingModeMetrics.At(TestingModeMetrics.CycleSeconds / 2);

        Assert.Equal(50f, metrics.Condition, 3);
        Assert.Equal(51f, metrics.Spiritbond, 3);
        Assert.Equal(metrics.Spiritbond * 0.3f, metrics.LeastSpiritbond, 3);
    }

    [Fact]
    public void The_end_state_holds_before_the_cycle_repeats()
    {
        var held = TestingModeMetrics.At(TestingModeMetrics.CycleSeconds + TestingModeMetrics.HoldSeconds / 2);
        var repeated = TestingModeMetrics.At(TestingModeMetrics.CycleSeconds + TestingModeMetrics.HoldSeconds);

        Assert.Equal(0f, held.Condition);
        Assert.Equal(100f, held.Spiritbond);
        Assert.Equal(100f, repeated.Condition);
    }

    [Fact]
    public void Spiritbond_points_are_shared_rather_than_allocated_per_frame()
        => Assert.Same(TestingModeMetrics.At(1).SpiritbondPoints, TestingModeMetrics.At(2).SpiritbondPoints);
}
