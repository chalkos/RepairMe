using Xunit;

namespace RepairMe.Tests;

public class PlayerInfoTests
{
    private const uint SomeMainHand = 12345;

    private static Func<uint, bool> Allows(bool allowed) => _ => allowed;

    private static Func<uint, int> UnlocksAt(int level) => _ => level;

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(100, true)]
    public void Land_and_hand_jobs_expect_an_off_hand_from_the_level_it_unlocks_at(byte level, bool expected)
        => Assert.Equal(expected, PlayerInfo.IsOffHandExpected(true, level, SomeMainHand, Allows(false), UnlocksAt(5)));

    [Theory]
    [InlineData(60, false)]
    [InlineData(61, true)]
    public void A_late_unlocking_off_hand_is_expected_only_from_its_level(byte level, bool expected)
        => Assert.Equal(expected, PlayerInfo.IsOffHandExpected(true, level, SomeMainHand, Allows(true), UnlocksAt(61)));

    [Fact]
    public void Land_and_hand_jobs_expect_no_off_hand_when_its_unlock_level_is_unknown()
        => Assert.False(PlayerInfo.IsOffHandExpected(true, 100, SomeMainHand, Allows(true), UnlocksAt(int.MaxValue)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Other_jobs_expect_an_off_hand_only_when_the_main_hand_allows_one(bool allowed)
        => Assert.Equal(allowed, PlayerInfo.IsOffHandExpected(false, 100, SomeMainHand, Allows(allowed), UnlocksAt(1)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_job_expects_an_off_hand_without_a_main_hand(bool isLandOrHand)
        => Assert.False(PlayerInfo.IsOffHandExpected(isLandOrHand, 100, 0, Allows(true), UnlocksAt(1)));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_main_hand_is_looked_up_without_its_high_quality_offset(bool isLandOrHand)
    {
        var looked = new List<uint>();
        PlayerInfo.IsOffHandExpected(isLandOrHand, 100, 1_000_777, id => { looked.Add(id); return true; }, id => { looked.Add(id); return 1; });

        Assert.Equal([777u], looked);
    }
}
