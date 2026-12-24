using System.Numerics;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Newtonsoft.Json;
using Xunit;

namespace RepairMe.Tests;

public class DtrVisibilityTests
{
    [Fact]
    public void First_registration_hides_both_entries_but_reload_keeps_dalamud_preferences()
    {
        var config = new Configuration();
        var condition = new Entry();
        var spiritbond = new Entry();
        _ = new PluginUi.DtrState(config, condition, spiritbond);

        Assert.True(condition.UserHidden);
        Assert.True(spiritbond.UserHidden);
        Assert.True(condition.Shown);
        Assert.True(spiritbond.Shown);

        var saved = JsonConvert.SerializeObject(config);
        var reloaded = JsonConvert.DeserializeObject<Configuration>(saved)!;
        condition.UserHidden = false;
        var state = new PluginUi.DtrState(reloaded, condition, spiritbond);

        Assert.True(state.ConditionVisible);
        Assert.False(state.SpiritbondVisible);
    }

    [Fact]
    public void Both_settings_interfaces_share_independent_visibility_preferences()
    {
        var condition = new Entry();
        var spiritbond = new Entry();
        var state = new PluginUi.DtrState(new Configuration(), condition, spiritbond);

        state.SpiritbondVisible = true;
        Assert.False(spiritbond.UserHidden);
        Assert.True(condition.UserHidden);

        condition.UserHidden = false;
        spiritbond.UserHidden = true;
        Assert.True(state.ConditionVisible);
        Assert.False(state.SpiritbondVisible);

        state.ConditionVisible = false;
        Assert.True(condition.UserHidden);
    }

    private sealed class Entry : IDtrBarEntry
    {
        public bool UserHidden { get; set; }
        public bool Shown { get; set; } = true;
        public string Title => string.Empty;
        public bool HasClickAction => false;
        public SeString? Text { get; set; }
        public SeString? Tooltip { get; set; }
        public ushort MinimumWidth { get; set; }
        public Action<DtrInteractionEvent>? OnClick { get; set; }
        public (Vector2 Min, Vector2 Max) ScreenBounds => default;
        public void Remove() { }
        public void Dispose() { }
    }
}
