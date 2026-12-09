using Xunit;

namespace RepairMe.Tests;

public class AlertStateTests
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, false, false, false)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, true, true)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, true, false)]
    public void An_alert_shows_when_enabled_and_either_active_or_unlocked(
        bool enabled, bool active, bool unlocked, bool expected)
    {
        var alert = active ? AlertState.Inactive() with { IsActive = true } : AlertState.Inactive();

        Assert.Equal(expected, alert.IsVisible(enabled, unlocked));
    }
}
