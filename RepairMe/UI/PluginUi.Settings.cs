using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace RepairMe
{
    internal partial class PluginUi
    {
        private readonly PositionCopyHistory _positionCopies = new();
        private readonly ResolutionOptionsCache _resolutionOptions = new();
        private int _selectedProfileIndex = -1;

        private DeclarativeWindow CreateSettingsWindow()
        {
            WindowItem[] header =
            [
                UiItem.SameLine(
                    UiItem.Checkbox("Move UI (pauses testing mode)##header-move", () => _moveUiEnabled, v => _moveUiEnabled = v, persist: false),
                    UiItem.Checkbox("Testing Mode##header-testing", () => _testingMode, v => _testingMode = v, persist: false),
                    UiItem.Checkbox("Hide when player is occupied##header-hide-occupied", () => _config.HideUiWhenOccupied, v => _config.HideUiWhenOccupied = v)),
                UiItem.Spacing(),
            ];

            WindowTab[] tabs = [ConditionTab(), SpiritbondTab(), MissingGearTab(), OtherTab()];

            return new DeclarativeWindow($"{Plugin.Name} Settings", header, tabs, _config.Save, initialCharsByLines: Layout.SettingsInitialCharsByLines);
        }

        private WindowTab ConditionTab() => UiItem.Tab("Condition",
            UiItem.Section("Toggles", openByDefault: true,
                UiItem.Checkbox("Show Bar##cond-bar", () => _config.BarConditionEnabled, v => _config.BarConditionEnabled = v),
                UiItem.SameLine(
                    UiItem.Checkbox("Show Percentage##cond-pct", () => _config.PercentConditionEnabled, v => _config.PercentConditionEnabled = v),
                    UiItem.Checkbox("Show Decimals##cond-dec", () => _config.PercentConditionShowDecimals, v => _config.PercentConditionShowDecimals = v),
                    UiItem.Checkbox("Show % Sign##cond-sign", () => _config.PercentConditionShowPercent, v => _config.PercentConditionShowPercent = v)),
                UiItem.Checkbox("Show Condition on DTR Bar##cond-dtr-enabled", () => _config.DtrConditionEnabled, v => _config.DtrConditionEnabled = v),
                UiItem.When(() => _config.DtrConditionEnabled,
                    UiItem.Checkbox("Show DTR Condition Label##cond-dtr", () => _config.ShowDtrConditionLabel, v => _config.ShowDtrConditionLabel = v)),
                UiItem.Checkbox("Show Condition Overlay Label##cond-label", () => _config.ConditionLabelEnabled, v => _config.ConditionLabelEnabled = v),
                UiItem.SameLine(
                    UiItem.Checkbox("Show alert when low##cond-low", () => _config.AlertConditionLowEnabled, v => _config.AlertConditionLowEnabled = v),
                    UiItem.Checkbox("Clicking alert opens repairs##cond-low-sc", () => _config.AlertConditionLowShortcut, v => _config.AlertConditionLowShortcut = v)),
                UiItem.SameLine(
                    UiItem.Checkbox("Show alert when critical##cond-crit", () => _config.AlertConditionCriticalEnabled, v => _config.AlertConditionCriticalEnabled = v),
                    UiItem.Checkbox("Clicking alert opens repairs##cond-crit-sc", () => _config.AlertConditionCriticalShortcut, v => _config.AlertConditionCriticalShortcut = v)),
                UiItem.SameLine(
                    UiItem.Checkbox("Show alert when repairable##cond-repair", () => _config.AlertConditionRepairableEnabled, v => _config.AlertConditionRepairableEnabled = v),
                    UiItem.Checkbox("Clicking alert opens repairs##cond-repair-sc", () => _config.AlertConditionRepairableShortcut, v => _config.AlertConditionRepairableShortcut = v))),
            UiItem.Section("Text", openByDefault: false,
                AlertTextInput("Equipment Repairable Text##cond-repairable-text", () => _config.AlertConditionRepairableText, v => _config.AlertConditionRepairableText = v),
                AlertTextInput("Equipment Low Text##cond-low-text", () => _config.AlertConditionLowText, v => _config.AlertConditionLowText = v),
                AlertTextInput("Equipment Critical Text##cond-critical-text", () => _config.AlertConditionCriticalText, v => _config.AlertConditionCriticalText = v),
                LabelTextInput("Condition Overlay Label Text##cond-label-text", () => _config.ConditionLabelText, v => _config.ConditionLabelText = v)),
            UiItem.Section("Thresholds", openByDefault: false,
                UiItem.Text("Threshold - Order is OK > Low > Critical. This affects the condition bar and alerts"),
                ThresholdSlider("Low Threshold##cond-low", alt: false, low: true),
                ThresholdSlider("Critical Threshold##cond-critical", alt: false, low: false),
                UiItem.Spacing(),
                UiItem.Text("Configure alternative alert thresholds for specific characters"),
                ThresholdSlider("Low Threshold Alt##cond-low-alt", alt: true, low: true),
                ThresholdSlider("Critical Threshold Alt##cond-critical-alt", alt: true, low: false),
                UiItem.Spacing(),
                UiItem.Button("Apply to current character##cond-apply-alt", () =>
                {
                    if (PlayerState.IsLoaded)
                        _config.AltCharacters[PlayerState.ContentId] = PlayerState.CharacterName + " @ " + PlayerState.HomeWorld.Value;
                }),
                UiItem.IconRowTable("cond-alt-characters", "Characters using the alternative thresholds",
                    UiIcon.Remove, "Shift+Click to remove from list",
                    () => _config.AltCharacters
                        .Select(entry => new IconRow(entry.Key.ToString(), entry.Value, () =>
                        {
                            if (RepairMe.Keys[Dalamud.Game.ClientState.Keys.VirtualKey.SHIFT])
                                _config.AltCharacters.Remove(entry.Key);
                        }))
                        .ToArray())),
            UiItem.Section("Appearance Settings", openByDefault: false,
                UiItem.Text("Positions"),
                PositionRow("Alert Condition Position", "cond-alert-pos", p => ref p.AlertCondition),
                PositionRow("Percentage Position", "cond-pct-pos", p => ref p.PercentCondition),
                PositionRow("Bar Position", "cond-bar-pos", p => ref p.BarCondition),
                PositionRow("Overlay Label Position", "cond-label-pos", p => ref p.ConditionLabel),
                BarSizeDrag("Bar Size##cond-size", () => _config.BarConditionSize, v => _config.BarConditionSize = v),
                NonNegativeDrag("Bar Rounding##cond-round", () => _config.BarConditionRounding, v => _config.BarConditionRounding = v),
                NonNegativeDrag("Border Size##cond-border", () => _config.BarConditionBorderSize, v => _config.BarConditionBorderSize = v),
                OrientationCombo("Bar Orientation##cond-orient", () => _config.BarConditionOrientation, v => _config.BarConditionOrientation = v),
                UiItem.Spacing(),
                UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                ScaleDrag("Alert Scale##cond-scale", () => _config.AlertConditionScale, v => _config.AlertConditionScale = v),
                UiItem.Spacing(),
                UiItem.Text("Overlay Label Scale (1.0 = default, adjust to resize)"),
                ScaleDrag("Label Scale##cond-labelscale", () => _config.ConditionLabelScale, v => _config.ConditionLabelScale = v),
                UiItem.Spacing(),
                UiItem.Text("Colors - They support transparency, including becoming fully transparent"),
                UiItem.Grid("cond-colors", 2,
                    UiItem.Color("Percentage Color", () => _config.PercentConditionColor, v => _config.PercentConditionColor = v),
                    UiItem.Color("Percentage Background", () => _config.PercentConditionBg, v => _config.PercentConditionBg = v),
                    UiItem.Color("Bar Color", () => _config.BarConditionOkColor, v => _config.BarConditionOkColor = v),
                    UiItem.Color("Bar Background", () => _config.BarConditionOkBackground, v => _config.BarConditionOkBackground = v),
                    UiItem.Color("Bar Low Color", () => _config.BarConditionLowColor, v => _config.BarConditionLowColor = v),
                    UiItem.Color("Bar Low Background", () => _config.BarConditionLowBackground, v => _config.BarConditionLowBackground = v),
                    UiItem.Color("Bar Critical Color", () => _config.BarConditionCriticalColor, v => _config.BarConditionCriticalColor = v),
                    UiItem.Color("Bar Critical Background", () => _config.BarConditionCriticalBackground, v => _config.BarConditionCriticalBackground = v),
                    UiItem.Color("Bar Border Color", () => _config.BarConditionBorderColor, v => _config.BarConditionBorderColor = v),
                    UiItem.Blank(),
                    UiItem.Color("Alert Repairable Text Color", () => _config.AlertConditionRepairableColor, v => _config.AlertConditionRepairableColor = v),
                    UiItem.Color("Alert Repairable Background", () => _config.AlertConditionRepairableBg, v => _config.AlertConditionRepairableBg = v),
                    UiItem.Color("Alert Low Text Color", () => _config.AlertConditionLowColor, v => _config.AlertConditionLowColor = v),
                    UiItem.Color("Alert Low Background", () => _config.AlertConditionLowBg, v => _config.AlertConditionLowBg = v),
                    UiItem.Color("Alert Critical Text Color", () => _config.AlertConditionCriticalColor, v => _config.AlertConditionCriticalColor = v),
                    UiItem.Color("Alert Critical Background", () => _config.AlertConditionCriticalBg, v => _config.AlertConditionCriticalBg = v),
                    UiItem.Color("Condition Overlay Label Color", () => _config.ConditionLabelColor, v => _config.ConditionLabelColor = v),
                    UiItem.Color("Condition Overlay Label Background", () => _config.ConditionLabelBg, v => _config.ConditionLabelBg = v))));

        private WindowTab SpiritbondTab() => UiItem.Tab("Spiritbond",
            UiItem.Section("Toggles", openByDefault: true,
                UiItem.Checkbox("Show Bar##sb-bar", () => _config.BarSpiritbondEnabled, v => _config.BarSpiritbondEnabled = v),
                UiItem.SameLine(
                    UiItem.Checkbox("Show Percentage##sb-pct", () => _config.PercentSpiritbondEnabled, v => _config.PercentSpiritbondEnabled = v),
                    UiItem.Checkbox("Show Decimals##sb-dec", () => _config.PercentSpiritbondShowDecimals, v => _config.PercentSpiritbondShowDecimals = v),
                    UiItem.Checkbox("Show % Sign##sb-sign", () => _config.PercentSpiritbondShowPercent, v => _config.PercentSpiritbondShowPercent = v),
                    UiItem.Checkbox("Also show least spiritbonded item##sb-minmax", () => _config.PercentSpiritbondShowMinMax, v => _config.PercentSpiritbondShowMinMax = v)),
                UiItem.Checkbox("Show Spiritbond on DTR Bar##sb-dtr-enabled", () => _config.DtrSpiritbondEnabled, v => _config.DtrSpiritbondEnabled = v),
                UiItem.When(() => _config.DtrSpiritbondEnabled,
                    UiItem.Checkbox("Show DTR Spiritbond Label##sb-dtr", () => _config.ShowDtrSpiritbondLabel, v => _config.ShowDtrSpiritbondLabel = v)),
                UiItem.Checkbox("Show Spiritbond Overlay Label##sb-label", () => _config.SpiritbondLabelEnabled, v => _config.SpiritbondLabelEnabled = v),
                UiItem.SameLine(
                    UiItem.Checkbox("Show alert when full##sb-full", () => _config.AlertSpiritbondFullEnabled, v => _config.AlertSpiritbondFullEnabled = v),
                    UiItem.Checkbox("Clicking alert opens spiritbond##sb-full-sc", () => _config.AlertSpiritbondShortcut, v => _config.AlertSpiritbondShortcut = v))),
            UiItem.Section("Text", openByDefault: false,
                AlertTextInput("Spiritbond Full Text##sb-full-text", () => _config.AlertSpiritbondFullText, v => _config.AlertSpiritbondFullText = v),
                LabelTextInput("Spiritbond Overlay Label Text##sb-label-text", () => _config.SpiritbondLabelText, v => _config.SpiritbondLabelText = v),
                UiItem.Width(Layout.ItemLevelInputChars, UiItem.TextInput("Min item level to track##sb-min-item-level",
                    () => _config.MinSpiritbondItemLevel.ToString(),
                    v =>
                    {
                        if (int.TryParse(v, out var value) && value is >= Settings.MinItemLevel and <= Settings.MaxItemLevel)
                            _config.MinSpiritbondItemLevel = value;
                    }, maxLength: DigitCount(Settings.MaxItemLevel), kind: TextInputKind.Digits)),
                UiItem.Text($"Enter a whole number from {Settings.MinItemLevel} to {Settings.MaxItemLevel}.")),
            UiItem.Section("Appearance Settings", openByDefault: false,
                UiItem.Text("Positions"),
                PositionRow("Alert Position", "sb-alert-pos", p => ref p.AlertSpiritbond),
                PositionRow("Percentage Position", "sb-pct-pos", p => ref p.PercentSpiritbond),
                PositionRow("Overlay Label Position", "sb-label-pos", p => ref p.SpiritbondLabel),
                PositionRow("Bar Position", "sb-bar-pos", p => ref p.BarSpiritbond),
                BarSizeDrag("Bar Size##sb-size", () => _config.BarSpiritbondSize, v => _config.BarSpiritbondSize = v),
                NonNegativeDrag("Bar Rounding##sb-round", () => _config.BarSpiritbondRounding, v => _config.BarSpiritbondRounding = v),
                NonNegativeDrag("Border Size##sb-border", () => _config.BarSpiritbondBorderSize, v => _config.BarSpiritbondBorderSize = v),
                OrientationCombo("Bar Orientation##sb-orient", () => _config.BarSpiritbondOrientation, v => _config.BarSpiritbondOrientation = v),
                UiItem.Spacing(),
                UiItem.Checkbox("Show all items in bar##sb-all", () => _config.BarSpiritbondShowAllItems, v => _config.BarSpiritbondShowAllItems = v),
                UiItem.Spacing(),
                UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                ScaleDrag("Alert Scale##sb-scale", () => _config.AlertSpiritbondFullScale, v => _config.AlertSpiritbondFullScale = v),
                UiItem.Spacing(),
                UiItem.Text("Overlay Label Scale (1.0 = default, adjust to resize)"),
                ScaleDrag("Label Scale##sb-labelscale", () => _config.SpiritbondLabelScale, v => _config.SpiritbondLabelScale = v),
                UiItem.Spacing(),
                UiItem.Text("Colors - They support transparency, including becoming fully transparent"),
                UiItem.Grid("sb-colors", 2,
                    UiItem.Color("Percentage Color", () => _config.PercentSpiritbondColor, v => _config.PercentSpiritbondColor = v),
                    UiItem.Color("Percentage Background", () => _config.PercentSpiritbondBg, v => _config.PercentSpiritbondBg = v),
                    UiItem.Color("Bar Color", () => _config.BarSpiritbondProgressColor, v => _config.BarSpiritbondProgressColor = v),
                    UiItem.Color("Bar Background", () => _config.BarSpiritbondProgressBackground, v => _config.BarSpiritbondProgressBackground = v),
                    UiItem.Color("Bar Full Color", () => _config.BarSpiritbondFullColor, v => _config.BarSpiritbondFullColor = v),
                    UiItem.Color("Bar Full Background", () => _config.BarSpiritbondFullBackground, v => _config.BarSpiritbondFullBackground = v),
                    UiItem.Color("Bar Border Color", () => _config.BarSpiritbondBorderColor, v => _config.BarSpiritbondBorderColor = v),
                    UiItem.Color("Bar Item color", () => _config.BarSpiritbondPointsColor, v => _config.BarSpiritbondPointsColor = v),
                    UiItem.Color("Alert Full Text Color", () => _config.AlertSpiritbondFullColor, v => _config.AlertSpiritbondFullColor = v),
                    UiItem.Color("Alert Full Background", () => _config.AlertSpiritbondFullBg, v => _config.AlertSpiritbondFullBg = v),
                    UiItem.Color("Spiritbond Overlay Label Color", () => _config.SpiritbondLabelColor, v => _config.SpiritbondLabelColor = v),
                    UiItem.Color("Spiritbond Overlay Label Background", () => _config.SpiritbondLabelBg, v => _config.SpiritbondLabelBg = v))));

        private WindowTab MissingGearTab() => UiItem.Tab("Missing",
            UiItem.Section("Toggles", openByDefault: true,
                UiItem.Checkbox("Show alert when gear slot is empty (job-aware)##missing-enabled", () => _config.AlertMissingGearEnabled, v => _config.AlertMissingGearEnabled = v)),
            UiItem.Section("Text", openByDefault: false,
                AlertTextInput("Missing Gear Alert Text (use {slot} for slot name)##missing-text", () => _config.AlertMissingGearText, v => _config.AlertMissingGearText = v)),
            UiItem.Section("Appearance Settings", openByDefault: false,
                UiItem.Text("Positions"),
                PositionRow("Missing Gear Alert Position", "missing-pos", p => ref p.AlertMissingGear),
                UiItem.Spacing(),
                UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                ScaleDrag("Alert Scale##missing-scale", () => _config.AlertMissingGearScale, v => _config.AlertMissingGearScale = v),
                UiItem.Spacing(),
                UiItem.Text("Colors"),
                UiItem.Grid("missing-colors", 2,
                    UiItem.Color("Missing Gear Color", () => _config.AlertMissingGearColor, v => _config.AlertMissingGearColor = v),
                    UiItem.Color("Missing Gear Background", () => _config.AlertMissingGearBg, v => _config.AlertMissingGearBg = v))));

        private WindowTab OtherTab() => UiItem.Tab("Other",
            UiItem.Section("Alert Sounds", openByDefault: true,
                UiItem.Text("SFX IDs are game sound effect IDs; 0 disables sound."),
                UiItem.Spacing(),
                SfxRow("Condition alert SFX", "other-sfx-condition", () => _config.ConditionAlertSfx, v => _config.ConditionAlertSfx = v),
                SfxRow("Spiritbond alert SFX", "other-sfx-spiritbond", () => _config.SpiritbondAlertSfx, v => _config.SpiritbondAlertSfx = v),
                SfxRow("Missing gear alert SFX", "other-sfx-missing", () => _config.MissingAlertSfx, v => _config.MissingAlertSfx = v),
                UiItem.Spacing(),
                UiItem.Button("Reset to defaults##other-sfx-reset", () =>
                {
                    _config.ConditionAlertSfx = Settings.DefaultAlertSfx;
                    _config.SpiritbondAlertSfx = Settings.DefaultAlertSfx;
                    _config.MissingAlertSfx = Settings.DefaultAlertSfx;
                })),
            UiItem.Section("Screen Resolution/Position", openByDefault: true,
                UiItem.Text("If you changed your resolution and want to copy position settings from other resolution"),
                UiItem.Text("Copy position settings from"),
                UiItem.SameLine(
                    UiItem.Width(Layout.ProfileComboChars, UiItem.Combo("##other-profile-source", () => _selectedProfileIndex,
                        () => _resolutionOptions.Get(_config.PositionProfiles),
                        v => _selectedProfileIndex = v, persist: false)),
                    UiItem.Button("Copy##other-profile-copy", () => _positionCopies.Copy(SelectedProfile(), _position)),
                    UiItem.Button("Undo last copy##other-profile-undo", () => _positionCopies.Undo()))),
            UiItem.Section("Debug", openByDefault: false,
                UiItem.Spacing(),
                UiItem.IconButton("other-debug", UiIcon.Bug, "Open Debug Window", ToggleDebugVisibility, persist: false)));

        private static WindowItem AlertTextInput(string label, Func<string> get, Action<string> set)
            => UiItem.Fill(UiItem.TextInput(label, get, set, Settings.AlertTextMaxLength));

        private static WindowItem LabelTextInput(string label, Func<string> get, Action<string> set)
            => UiItem.Fill(UiItem.TextInput(label, get, set, Settings.LabelTextMaxLength, TextInputKind.NoBlanks));

        private static WindowItem BarSizeDrag(string label, Func<Vector2> get, Action<Vector2> set)
            => UiItem.DragFloat2(label, get, set, new DragRange(Min: 1f, Max: float.MaxValue));

        private static WindowItem NonNegativeDrag(string label, Func<float> get, Action<float> set)
            => UiItem.DragFloat(label, get, set, new DragRange(Min: 0f, Max: float.MaxValue));

        private static WindowItem ScaleDrag(string label, Func<float> get, Action<float> set)
            => UiItem.DragFloat(label, get, set, new DragRange(
                Speed: Settings.OverlayScaleStep,
                Min: Settings.MinOverlayScale,
                Max: Settings.MaxOverlayScale,
                Decimals: DecimalPlaces(Settings.OverlayScaleStep)));

        /// <summary>Decimal places needed to show every multiple of <paramref name="step"/>, e.g. 2 for 0.05.</summary>
        private static int DecimalPlaces(float step) => (int)Math.Ceiling(-Math.Log10(step));

        private static int DigitCount(long value) => value.ToString(CultureInfo.InvariantCulture).Length;

        private static WindowItem OrientationCombo(string label, Func<BarOrientation> get, Action<BarOrientation> set)
            => UiItem.Combo(label, () => (int)get(), BarOrientations.Labels, v => set((BarOrientation)v));

        /// <summary>A position drag, a reset-to-default button and a label on one line, bound to the active profile.</summary>
        private WindowItem PositionRow(string label, string id, PositionSelector position)
            => UiItem.SameLine(
                UiItem.DragFloat2("##" + id, () => position(_position), v => position(_position) = v),
                UiItem.Button($"reset##{id}-reset", () => position(_position) = position(new PositionProfile())),
                UiItem.Text(label));

        private WindowItem ThresholdSlider(string label, bool alt, bool low)
            => UiItem.SliderInt(label,
                () => low ? ConditionThresholds.For(_config, alt).Low : ConditionThresholds.For(_config, alt).Critical,
                v =>
                {
                    var thresholds = ConditionThresholds.For(_config, alt);
                    (low ? thresholds.WithLow(v) : thresholds.WithCritical(v)).ApplyTo(_config, alt);
                },
                0, ConditionThresholds.Max);

        private static WindowItem SfxRow(string label, string id, Func<uint> get, Action<uint> set)
            => UiItem.SameLine(
                UiItem.Width(Layout.SfxInputChars, UiItem.TextInput($"{label}##{id}",
                    () => get().ToString(),
                    v =>
                    {
                        if (uint.TryParse(v, out var parsed))
                            set(parsed);
                    },
                    maxLength: DigitCount(uint.MaxValue),
                    kind: TextInputKind.Digits)),
                UiItem.Button($"play##{id}-play", () => GameActions.PlaySound(get()), persist: false));

        private PositionProfile? SelectedProfile()
        {
            var keys = _resolutionOptions.Get(_config.PositionProfiles);
            return _selectedProfileIndex >= 0 && _selectedProfileIndex < keys.Length
                ? _config.PositionProfiles.GetValueOrDefault(keys[_selectedProfileIndex])
                : null;
        }
    }
}
