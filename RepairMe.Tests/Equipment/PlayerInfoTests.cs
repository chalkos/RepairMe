using Xunit;

namespace RepairMe.Tests;

public class PlayerInfoTests
{
    private const uint Land = 32;
    private const uint Hand = 33;
    private const uint War = 30;
    private const uint Magic = 31;
    private const uint Carpenter = 8;
    private const uint Miner = 16;
    private const uint Fisher = 18;
    private const uint Paladin = 19;
    private const uint WhiteMage = 24;
    private const uint Warrior = 21;
    private const uint SomeMainHand = 12345;

    private static Func<uint, bool> Allows(bool allowed) => _ => allowed;

    [Theory]
    [InlineData(Carpenter, Hand)]
    [InlineData(Miner, Land)]
    public void Land_and_hand_jobs_expect_an_off_hand_even_without_a_main_hand(uint job, uint category)
        => Assert.True(PlayerInfo.IsOffHandExpected(job, category, 100, 0, Allows(false)));

    [Theory]
    [InlineData(Paladin, War, true)]
    [InlineData(WhiteMage, Magic, true)]
    [InlineData(Warrior, War, false)]
    public void Other_jobs_expect_an_off_hand_only_when_the_main_hand_allows_one(uint job, uint category, bool allowed)
        => Assert.Equal(allowed, PlayerInfo.IsOffHandExpected(job, category, 100, SomeMainHand, Allows(allowed)));

    [Fact]
    public void Jobs_with_no_main_hand_expect_no_off_hand_unless_land_or_hand()
        => Assert.False(PlayerInfo.IsOffHandExpected(WhiteMage, Magic, 100, 0, Allows(true)));

    [Fact]
    public void The_main_hand_is_looked_up_without_its_high_quality_offset()
    {
        uint looked = 0;
        PlayerInfo.IsOffHandExpected(WhiteMage, Magic, 100, 1_000_777, id => { looked = id; return true; });

        Assert.Equal(777u, looked);
    }

    [Theory]
    [InlineData(60, false)]
    [InlineData(61, true)]
    public void Fisher_expects_an_off_hand_from_the_spearfishing_gig_level(byte level, bool expected)
        => Assert.Equal(expected, PlayerInfo.IsOffHandExpected(Fisher, Land, level, SomeMainHand, Allows(true)));
}
