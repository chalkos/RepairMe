using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Data;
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

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(40000u)]
    [InlineData(499_999u)]
    [InlineData(1_000_001u)]
    [InlineData(1_040_000u)]
    public void Normalizing_an_item_id_agrees_with_dalamud_for_normal_and_high_quality_ids(uint rawItemId)
        => Assert.Equal(ItemUtil.GetBaseId(rawItemId).ItemId, EquipmentAnalysis.NormalizeItemId(rawItemId));

    [Fact]
    public void Dalamud_also_strips_the_collectable_offset_which_equipped_items_never_carry()
        => Assert.NotEqual(ItemUtil.GetBaseId(750_000u).ItemId, EquipmentAnalysis.NormalizeItemId(750_000u));

    [Fact]
    public void The_high_quality_offset_is_the_one_dalamud_uses()
    {
        Assert.True(ItemUtil.IsHighQuality(Equipment.HighQualityItemIdOffset));
        Assert.False(ItemUtil.IsHighQuality(Equipment.HighQualityItemIdOffset - 1));
    }
}

public class DerivableGameDataTests(GameDataFixture fixture) : IClassFixture<GameDataFixture>
{
    private const uint FirstJob = 1;
    private const uint LastJob = 42;

    [GameDataFact]
    public void Dohdol_job_index_marks_exactly_the_land_and_hand_jobs()
    {
        var jobs = fixture.Get(Language.English).GetExcelSheet<ClassJob>(Language.English)!
            .Where(job => job.RowId is >= FirstJob and <= LastJob);
        var byCategory = jobs.Where(j => j.ClassJobCategory.RowId is Jobs.ClassJobCategoryLand or Jobs.ClassJobCategoryHand).Select(j => j.RowId);
        var byIndex = jobs.Where(j => j.DohDolJobIndex >= 0).Select(j => j.RowId);

        Assert.Equal(byCategory, byIndex);
    }

    [GameDataFact]
    public void Fisher_is_found_by_its_english_name()
    {
        var fisher = fixture.Get(Language.English).GetExcelSheet<ClassJob>(Language.English)!
            .Single(job => job.NameEnglish.ExtractText() == "Fisher");

        Assert.Equal(Jobs.FisherClassJobId, fisher.RowId);
    }

    [GameDataFact]
    public void The_lowest_off_hand_level_a_job_can_equip_gives_the_spearfishing_gig_level_for_fisher_only()
    {
        var lowest = LowestOffHandLevelByJob();

        Assert.Equal(Jobs.SpearfishingGigLevel, lowest[Jobs.FisherClassJobId]);
        Assert.All(lowest.Where(pair => pair.Key != Jobs.FisherClassJobId), pair => Assert.True(pair.Value < Jobs.SpearfishingGigLevel, $"job {pair.Key}: {pair.Value}"));
    }

    [GameDataFact]
    public void Crafters_and_the_other_gatherers_can_equip_an_off_hand_from_level_five_at_the_latest()
        => Assert.All(LowestOffHandLevelByJob().Where(pair => pair.Key != Jobs.FisherClassJobId), pair => Assert.True(pair.Value <= 5, $"job {pair.Key}: {pair.Value}"));

    [GameDataFact]
    public void No_item_level_exceeds_the_settings_maximum()
        => Assert.True(fixture.Get(Language.English).GetExcelSheet<Item>()!.Max(item => item.LevelItem.RowId) <= Settings.MaxItemLevel);

    private Dictionary<uint, int> LowestOffHandLevelByJob()
    {
        var data = fixture.Get(Language.English);
        var jobs = data.GetExcelSheet<ClassJob>(Language.English)!;
        var categories = data.GetExcelSheet<ClassJobCategory>()!;
        var flags = typeof(ClassJobCategory).GetProperties().Where(p => p.PropertyType == typeof(bool)).ToDictionary(p => p.Name);
        var offHands = data.GetExcelSheet<Item>()!
            .Where(item => item.EquipSlotCategory.RowId != 0 && item.ClassJobCategory.RowId != 0 && item.EquipSlotCategory.Value.OffHand == 1)
            .ToList();

        return jobs
            .Where(job => job.DohDolJobIndex >= 0 && flags.ContainsKey(job.Abbreviation.ExtractText()))
            .ToDictionary(
                job => job.RowId,
                job => offHands
                    .Where(item => (bool)flags[job.Abbreviation.ExtractText()].GetValue(categories.GetRow(item.ClassJobCategory.RowId))!)
                    .Min(item => (int)item.LevelEquip));
    }
}
