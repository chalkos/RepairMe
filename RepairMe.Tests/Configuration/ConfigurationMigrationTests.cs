using System.Numerics;
using Newtonsoft.Json;
using Xunit;

namespace RepairMe.Tests;

public class ConfigurationMigrationTests
{
    private static PositionProfile LegacyProfile() => new()
    {
        AlertLowCondition = new Vector2(111, 222),
        AlertCriticalCondition = new Vector2(333, 444),
    };

    [Fact]
    public void Existing_label_preferences_do_not_enable_dtr_entries()
    {
        var conf = JsonConvert.DeserializeObject<Configuration>(
            """{ "ShowDtrConditionLabel": false, "ShowDtrSpiritbondLabel": true }""")!;

        Assert.False(conf.DtrConditionEnabled);
        Assert.False(conf.DtrSpiritbondEnabled);
        Assert.False(conf.ShowDtrConditionLabel);
        Assert.True(conf.ShowDtrSpiritbondLabel);
    }

    [Fact]
    public void A_new_configuration_starts_at_the_current_version_and_needs_no_migration()
    {
        var conf = new Configuration();

        Assert.Equal(Settings.Version, conf.Version);
        Assert.False(conf.Migrate());
    }

    [Fact]
    public void Version_1_configs_fold_legacy_alert_positions_and_move_to_the_current_version()
    {
        var conf = new Configuration { Version = 1 };
        conf.PositionProfiles["1920x1080"] = LegacyProfile();

        Assert.True(conf.Migrate());

        Assert.Equal(Settings.Version, conf.Version);
        Assert.Equal(new Vector2(111, 222), conf.PositionProfiles["1920x1080"].AlertCondition);
        Assert.Null(conf.PositionProfiles["1920x1080"].AlertLowCondition);
    }

    [Fact]
    public void Version_0_configs_also_fold_legacy_alert_positions()
    {
        var conf = new Configuration { Version = 0 };
        conf.PositionProfiles["1920x1080"] = LegacyProfile();

        Assert.True(conf.Migrate());

        Assert.Equal(Settings.Version, conf.Version);
        Assert.Equal(new Vector2(111, 222), conf.PositionProfiles["1920x1080"].AlertCondition);
    }

    [Fact]
    public void Saved_configs_with_integer_orientations_and_retired_fields_still_load()
    {
        var conf = JsonConvert.DeserializeObject<Configuration>(
            """{ "PositionsMigrated": false, "BarConditionOrientation": 3, "BarSpiritbondOrientation": 1 }""")!;

        Assert.Equal(BarOrientation.BottomToTop, conf.BarConditionOrientation);
        Assert.Equal(BarOrientation.RightToLeft, conf.BarSpiritbondOrientation);
    }

    [Fact]
    public void Orientations_are_saved_as_integers()
        => Assert.Contains("\"BarConditionOrientation\":2",
            JsonConvert.SerializeObject(new Configuration { BarConditionOrientation = BarOrientation.TopToBottom }));

    [Fact]
    public void Current_configs_are_left_untouched()
    {
        var conf = new Configuration();
        conf.PositionProfiles["1920x1080"] = LegacyProfile();

        Assert.False(conf.Migrate());

        Assert.Equal(new Vector2(111, 222), conf.PositionProfiles["1920x1080"].AlertLowCondition);
    }
}
