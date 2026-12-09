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
    public void Class_job_categories_are_identical_in_every_language()
    {
        var english = JobRows(fixture.Get(Language.English), Language.English).ToDictionary(j => j.RowId, j => j.ClassJobCategory.RowId);

        foreach (var language in GameDataFixture.Languages)
            foreach (var job in JobRows(fixture.Get(language), language))
                Assert.Equal(english[job.RowId], job.ClassJobCategory.RowId);
    }

    [GameDataFact]
    public void Land_and_hand_category_ids_cover_exactly_the_gathering_and_crafting_jobs()
    {
        var jobs = JobRows(fixture.Get(Language.English), Language.English).ToList();

        Assert.Equal(LandJobs, jobs.Where(j => j.ClassJobCategory.RowId == Jobs.ClassJobCategoryLand).Select(j => j.RowId));
        Assert.Equal(HandJobs, jobs.Where(j => j.ClassJobCategory.RowId == Jobs.ClassJobCategoryHand).Select(j => j.RowId));
    }

    [GameDataFact]
    public void Fisher_is_the_class_job_the_spearfishing_rule_targets()
        => Assert.Equal("Fisher", fixture.Get(Language.English).GetExcelSheet<ClassJob>(Language.English)!.GetRow(Jobs.FisherClassJobId).NameEnglish.ExtractText());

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
