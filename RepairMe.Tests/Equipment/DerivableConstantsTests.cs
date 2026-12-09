using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;
using Xunit;

namespace RepairMe.Tests;

public class DerivableConstantsTests
{
    [Fact]
    public void Slot_names_line_up_with_the_slot_indices()
    {
        Assert.Equal(Equipment.ContainerSize, Equipment.SlotNames.Length);
        Assert.Equal("Main Hand", Equipment.SlotNames[Equipment.SlotMainHand]);
        Assert.Equal("Off Hand", Equipment.SlotNames[Equipment.SlotOffHand]);
        Assert.Equal("Head", Equipment.SlotNames[Equipment.SlotHead]);
        Assert.Equal("Body", Equipment.SlotNames[Equipment.SlotBody]);
        Assert.Equal("Hands", Equipment.SlotNames[Equipment.SlotHands]);
        Assert.Equal("Belt", Equipment.SlotNames[(int)RaptureGearsetModule.GearsetItemIndex.Belt]);
        Assert.Equal("Legs", Equipment.SlotNames[Equipment.SlotLegs]);
        Assert.Equal("Feet", Equipment.SlotNames[Equipment.SlotFeet]);
        Assert.Equal("Ear", Equipment.SlotNames[Equipment.SlotEar]);
        Assert.Equal("Neck", Equipment.SlotNames[Equipment.SlotNeck]);
        Assert.Equal("Bracer", Equipment.SlotNames[Equipment.SlotBracer]);
        Assert.Equal("Ring 1", Equipment.SlotNames[Equipment.SlotRing1]);
        Assert.Equal("Ring 2", Equipment.SlotNames[Equipment.SlotRing2]);
        Assert.Equal("Soul Crystal", Equipment.SlotNames[Equipment.SlotSoulCrystal]);
    }

    [Fact]
    public void The_belt_is_the_only_slot_in_the_container_without_a_constant()
    {
        var named = new[]
        {
            Equipment.SlotMainHand, Equipment.SlotOffHand, Equipment.SlotHead, Equipment.SlotBody, Equipment.SlotHands,
            Equipment.SlotLegs, Equipment.SlotFeet, Equipment.SlotEar, Equipment.SlotNeck, Equipment.SlotBracer,
            Equipment.SlotRing1, Equipment.SlotRing2, Equipment.SlotSoulCrystal,
        };

        Assert.Equal([(int)RaptureGearsetModule.GearsetItemIndex.Belt], Enumerable.Range(0, Equipment.ContainerSize).Except(named));
        Assert.DoesNotContain((int)RaptureGearsetModule.GearsetItemIndex.Belt, Equipment.CoreExpectedSlots);
    }
}

public class DerivableGameDataTests(GameDataFixture fixture) : IClassFixture<GameDataFixture>
{
    [GameDataFact]
    public void No_item_level_exceeds_the_settings_maximum()
        => Assert.True(fixture.Get(Lumina.Data.Language.English).GetExcelSheet<Item>()!.Max(item => item.LevelItem.RowId) <= Settings.MaxItemLevel);
}
