using Xunit;

namespace RepairMe.Tests;

// ConditionBand is internal, so theory data passes it as int.
public class ConditionThresholdsTests
{
    private static readonly ConditionThresholds Defaults = new(Low: 50, Critical: 30);

    [Theory]
    [InlineData(0f, (int)ConditionBand.Critical)]
    [InlineData(30f, (int)ConditionBand.Critical)]
    [InlineData(30.5f, (int)ConditionBand.Low)]
    [InlineData(50f, (int)ConditionBand.Low)]
    [InlineData(51f, (int)ConditionBand.Worn)]
    [InlineData(99.9f, (int)ConditionBand.Worn)]
    [InlineData(100f, (int)ConditionBand.Full)]
    [InlineData(150f, (int)ConditionBand.Full)]
    public void Condition_falls_into_the_band_its_thresholds_define(float condition, int expected)
        => Assert.Equal((ConditionBand)expected, Defaults.Classify(condition));

    [Theory]
    [InlineData(70, 70)]
    [InlineData(30, 31)]
    [InlineData(10, 31)]
    [InlineData(120, 100)]
    public void Low_stays_above_critical_and_within_range(int requested, int expected)
        => Assert.Equal(new ConditionThresholds(expected, 30), Defaults.WithLow(requested));

    [Theory]
    [InlineData(20, 20)]
    [InlineData(50, 49)]
    [InlineData(80, 49)]
    [InlineData(-5, 0)]
    public void Critical_stays_below_low_and_within_range(int requested, int expected)
        => Assert.Equal(new ConditionThresholds(50, expected), Defaults.WithCritical(requested));

    [Fact]
    public void Out_of_order_stored_thresholds_do_not_throw()
    {
        var broken = new ConditionThresholds(Low: 0, Critical: 100);

        Assert.Equal(100, broken.WithLow(40).Low);
        Assert.Equal(0, broken.WithCritical(40).Critical);
    }

    [Fact]
    public void Alt_thresholds_are_read_and_written_separately()
    {
        var conf = new Configuration();
        new ConditionThresholds(60, 20).ApplyTo(conf, isAlt: true);

        Assert.Equal(new ConditionThresholds(60, 20), ConditionThresholds.For(conf, isAlt: true));
        Assert.Equal(new ConditionThresholds(50, 30), ConditionThresholds.For(conf, isAlt: false));
    }
}
