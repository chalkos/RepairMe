using System.Numerics;
using Newtonsoft.Json;
using Xunit;

namespace RepairMe.Tests;

public class PositionProfileTests
{
    [Fact]
    public void Legacy_alert_positions_fold_into_AlertCondition_and_are_not_written_back()
    {
        const string json = """
            { "ResolutionWidth": 1920, "ResolutionHeight": 1080,
              "AlertLowCondition": { "X": 111, "Y": 222 },
              "AlertCriticalCondition": { "X": 333, "Y": 444 } }
            """;

        var profile = JsonConvert.DeserializeObject<PositionProfile>(json)!;
        profile.MigrateLegacyAlertPositions();

        Assert.Equal(new Vector2(111, 222), profile.AlertCondition);
        Assert.DoesNotContain("AlertLowCondition", JsonConvert.SerializeObject(profile));
    }

    [Fact]
    public void Migration_keeps_existing_AlertCondition_when_no_legacy_fields()
    {
        var profile = JsonConvert.DeserializeObject<PositionProfile>(
            """{ "AlertCondition": { "X": 7, "Y": 8 } }""")!;

        profile.MigrateLegacyAlertPositions();

        Assert.Equal(new Vector2(7, 8), profile.AlertCondition);
    }

    [Fact]
    public void CopyFrom_keeps_the_target_resolution()
    {
        var target = new PositionProfile { ResolutionWidth = 1920, ResolutionHeight = 1080 };
        var source = new PositionProfile { ResolutionWidth = 3840, ResolutionHeight = 2160, BarCondition = new Vector2(9, 9) };

        target.CopyFrom(source);

        Assert.Equal("1920x1080", target.Id);
        Assert.Equal(new Vector2(9, 9), target.BarCondition);
    }

    [Fact]
    public void Default_overlay_positions_do_not_stack_on_top_of_each_other()
    {
        const float MinSeparation = 20f;
        var p = new PositionProfile();
        var positions = new Dictionary<string, Vector2>
        {
            [nameof(p.PercentCondition)] = p.PercentCondition,
            [nameof(p.AlertCondition)] = p.AlertCondition,
            [nameof(p.AlertMissingGear)] = p.AlertMissingGear,
            [nameof(p.BarCondition)] = p.BarCondition,
            [nameof(p.ConditionLabel)] = p.ConditionLabel,
            [nameof(p.BarSpiritbond)] = p.BarSpiritbond,
            [nameof(p.PercentSpiritbond)] = p.PercentSpiritbond,
            [nameof(p.AlertSpiritbond)] = p.AlertSpiritbond,
            [nameof(p.SpiritbondLabel)] = p.SpiritbondLabel,
        };

        var overlapping = (from a in positions
                           from b in positions
                           where string.CompareOrdinal(a.Key, b.Key) < 0
                                 && Math.Abs(a.Value.X - b.Value.X) < MinSeparation
                                 && Math.Abs(a.Value.Y - b.Value.Y) < MinSeparation
                           select $"{a.Key}/{b.Key}").ToList();

        Assert.Empty(overlapping);
    }
}

public class PositionCopyHistoryTests
{
    private static PositionProfile Profile(float x) => new() { BarCondition = new Vector2(x, x) };

    [Fact]
    public void Copy_overwrites_the_target_and_undo_restores_it()
    {
        var history = new PositionCopyHistory();
        var source = Profile(1);
        var target = Profile(2);

        Assert.True(history.Copy(source, target));
        Assert.Equal(new Vector2(1, 1), target.BarCondition);

        Assert.True(history.Undo());
        Assert.Equal(new Vector2(2, 2), target.BarCondition);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Copying_nothing_keeps_the_previous_undo()
    {
        var history = new PositionCopyHistory();
        var target = Profile(2);
        history.Copy(Profile(1), target);

        Assert.False(history.Copy(null, target));
        Assert.False(history.Copy(target, target));

        history.Undo();
        Assert.Equal(new Vector2(2, 2), target.BarCondition);
    }

    [Fact]
    public void Undo_restores_the_profile_that_was_copied_into()
    {
        var history = new PositionCopyHistory();
        var copiedInto = Profile(2);
        history.Copy(Profile(1), copiedInto);

        var unrelated = Profile(5);
        history.Undo();

        Assert.Equal(new Vector2(2, 2), copiedInto.BarCondition);
        Assert.Equal(new Vector2(5, 5), unrelated.BarCondition);
    }

    [Fact]
    public void Undo_without_a_copy_does_nothing()
        => Assert.False(new PositionCopyHistory().Undo());
}

public class ResolutionOptionsCacheTests
{
    private static Dictionary<string, PositionProfile> Profiles(params string[] ids)
        => ids.ToDictionary(id => id, _ => new PositionProfile());

    [Fact]
    public void Options_list_the_profile_names()
    {
        var cache = new ResolutionOptionsCache();

        Assert.Equal(new[] { "1920x1080", "3840x2160" }, cache.Get(Profiles("1920x1080", "3840x2160")));
    }

    [Fact]
    public void The_same_array_is_reused_while_the_profile_count_is_unchanged()
    {
        var cache = new ResolutionOptionsCache();
        var profiles = Profiles("1920x1080");

        Assert.Same(cache.Get(profiles), cache.Get(profiles));
    }

    [Fact]
    public void The_list_refreshes_when_a_profile_is_added()
    {
        var cache = new ResolutionOptionsCache();
        var profiles = Profiles("1920x1080");
        cache.Get(profiles);

        profiles["3840x2160"] = new PositionProfile();

        Assert.Equal(new[] { "1920x1080", "3840x2160" }, cache.Get(profiles));
    }

    [Fact]
    public void Invalidate_forces_a_rebuild_even_when_the_count_matches()
    {
        var cache = new ResolutionOptionsCache();
        var profiles = Profiles("1920x1080");
        var before = cache.Get(profiles);

        cache.Invalidate();

        Assert.NotSame(before, cache.Get(profiles));
    }
}
