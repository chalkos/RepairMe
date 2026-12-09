using Lumina;
using Lumina.Data;
using Lumina.Excel.Sheets;
using Xunit;

namespace RepairMe.Tests;

public sealed class GameDataFactAttribute : FactAttribute
{
    internal const string PathVariable = "REPAIRME_GAME_PATH";

    public GameDataFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(PathVariable)))
            Skip = $"Set {PathVariable} to the game's sqpack folder to run the game data tests.";
    }
}

public sealed class GameDataFixture
{
    private readonly Dictionary<Language, GameData> _byLanguage = new();

    public static IReadOnlyList<Language> Languages { get; } = [Language.English, Language.Japanese, Language.German, Language.French];

    public GameData Get(Language language)
    {
        if (!_byLanguage.TryGetValue(language, out var data))
        {
            var path = Environment.GetEnvironmentVariable(GameDataFactAttribute.PathVariable)!;
            _byLanguage[language] = data = new GameData(path, new LuminaOptions { DefaultExcelLanguage = language });
        }

        return data;
    }
}

public class GameDataTests(GameDataFixture fixture) : IClassFixture<GameDataFixture>
{
    private const uint FirstJob = 1;
    private const uint LastJob = 42;
    private static readonly uint[] LandJobs = [16, 17, 18];
    private static readonly uint[] HandJobs = [8, 9, 10, 11, 12, 13, 14, 15];

    private static IEnumerable<ClassJob> JobRows(GameData data, Language language)
        => data.GetExcelSheet<ClassJob>(language)!.Where(job => job.RowId is >= FirstJob and <= LastJob);

    [GameDataFact]
    public void Every_job_resolves_a_non_empty_abbreviation_by_row_id_in_every_language()
    {
        foreach (var language in GameDataFixture.Languages)
        {
            var sheet = fixture.Get(language).GetExcelSheet<ClassJob>(language)!;
            for (var id = FirstJob; id <= LastJob; id++)
                Assert.NotEqual(string.Empty, PlayerInfo.GetClassJobAbbreviation(id, sheet));
        }
    }

    [GameDataFact]
    public void Abbreviations_are_localized_so_they_cannot_be_used_as_lookup_keys()
    {
        var english = JobRows(fixture.Get(Language.English), Language.English).ToDictionary(j => j.RowId, j => j.Abbreviation.ExtractText());
        var german = JobRows(fixture.Get(Language.German), Language.German).ToDictionary(j => j.RowId, j => j.Abbreviation.ExtractText());

        Assert.Contains(english, pair => german[pair.Key] != pair.Value);
    }

    [GameDataFact]
    public void The_dohdol_job_index_marks_exactly_the_gathering_and_crafting_jobs()
    {
        var jobs = JobRows(fixture.Get(Language.English), Language.English).Where(j => j.DohDolJobIndex >= 0).Select(j => j.RowId);

        Assert.Equal(HandJobs.Concat(LandJobs).OrderBy(id => id), jobs);
    }

    [GameDataFact]
    public void The_dohdol_job_index_is_identical_in_every_language()
    {
        var english = JobRows(fixture.Get(Language.English), Language.English).ToDictionary(j => j.RowId, j => j.DohDolJobIndex);

        foreach (var language in GameDataFixture.Languages)
            foreach (var job in JobRows(fixture.Get(language), language))
                Assert.Equal(english[job.RowId], job.DohDolJobIndex);
    }

    [GameDataFact]
    public void Off_hand_tools_unlock_at_the_level_their_main_hand_tool_category_gives()
    {
        var data = fixture.Get(Language.English);
        var items = data.GetExcelSheet<Item>()!;
        var uiCategories = data.GetExcelSheet<ItemUICategory>()!;
        var unlockLevels = new OffHandUnlockLevels(items);

        var byTool = items
            .Where(item => item.EquipSlotCategory.RowId != 0 && item.EquipSlotCategory.Value.MainHand == 1)
            .GroupBy(item => uiCategories.GetRow(item.ItemUICategory.RowId).Name.ExtractText())
            .Where(group => group.Key.EndsWith("Primary Tool"))
            .ToDictionary(group => group.Key, group => group.Select(item => unlockLevels.For(item.RowId)).Distinct().ToList());

        Assert.Equal(11, byTool.Count);
        Assert.All(byTool.Values, levels => Assert.Single(levels));
        Assert.Equal(61, byTool["Fisher's Primary Tool"][0]);
        Assert.Equal(5, byTool["Carpenter's Primary Tool"][0]);
        Assert.Equal(1, byTool["Culinarian's Primary Tool"][0]);
        Assert.Equal(1, byTool["Miner's Primary Tool"][0]);
        Assert.Equal(1, byTool["Botanist's Primary Tool"][0]);
        Assert.All(byTool.Where(pair => pair.Key != "Fisher's Primary Tool"), pair => Assert.True(pair.Value[0] <= 5, pair.Key));
    }

    [GameDataFact]
    public void Off_hand_is_allowed_exactly_for_shield_caster_and_tool_main_hands()
    {
        var data = fixture.Get(Language.English);
        var items = data.GetExcelSheet<Item>()!;
        var uiCategories = data.GetExcelSheet<ItemUICategory>()!;
        var allowsOffHand = PlayerInfo.OffHandAllowedLookup(items);

        var mainHands = items
            .Where(item => item.EquipSlotCategory.RowId != 0 && item.EquipSlotCategory.Value.MainHand == 1)
            .GroupBy(item => item.ItemUICategory.RowId)
            .ToList();
        Assert.NotEmpty(mainHands);

        var allowedCategories = new List<string>();
        foreach (var category in mainHands)
        {
            var results = category.Select(item => allowsOffHand(item.RowId)).Distinct().ToList();
            Assert.Single(results);
            if (results[0])
                allowedCategories.Add(uiCategories.GetRow(category.Key).Name.ExtractText());
        }

        Assert.Contains("Gladiator's Arm", allowedCategories);
        Assert.Contains("One-handed Thaumaturge's Arm", allowedCategories);
        Assert.Contains("One-handed Conjurer's Arm", allowedCategories);
        Assert.Contains("Beastmaster's Arm", allowedCategories);
        Assert.DoesNotContain("Two-handed Thaumaturge's Arm", allowedCategories);
        Assert.DoesNotContain("Two-handed Conjurer's Arm", allowedCategories);
        Assert.All(allowedCategories, name => Assert.True(
            name is "Gladiator's Arm" or "One-handed Thaumaturge's Arm" or "One-handed Conjurer's Arm" or "Beastmaster's Arm" || name.EndsWith("Primary Tool"),
            name));
    }
}
