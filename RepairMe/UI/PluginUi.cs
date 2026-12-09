using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel;
using EquipmentConstants = RepairMe.RepairMeConstants.Equipment;
using UiConstants = RepairMe.RepairMeConstants.Ui;

namespace RepairMe
{
    internal partial class PluginUi : IDisposable
    {
        private static readonly PositionProfile DefaultPositions = new();

        // reference fields
        /// <summary>Cached configuration reference — loaded once in constructor to avoid repeated GetOrLoad() lock contention.</summary>
        private readonly Configuration _conf;
        /// <summary>Access to cached configuration.</summary>
        private Configuration Conf => _conf;
        private readonly EquipmentTracker tracker;

        private static IPlayerState PlayerState => RepairMe.PlayerState;

        private readonly WindowRegistry _windows = new(UiConstants.WindowSystemName);
        private readonly DeclarativeWindow _settingsWindow;
        private readonly DeclarativeWindow _debugWindow;
        private readonly DtrState _dtr = new();
        private readonly AlertFontState _alertFonts;
        private readonly AlertStateEvaluator _alertStateEvaluator = new();
        private readonly OverlayDragState _drag = new();
        private readonly PositionCopyHistory _positionCopies = new();
        private readonly ResolutionOptionsCache _resolutionOptions = new();
        private readonly Stopwatch _testingTimer = Stopwatch.StartNew();

        private PositionProfile _position = new();
        private DisplayMetrics _metrics = DisplayMetrics.Initial;
        private bool _moveUiEnabled;
        private bool _testingMode;
        private bool _isDrawingFirstFrame = true;
        private string _currentResolutionId = string.Empty;
        private int _selectedProfileIndex = -1;

        private ExcelSheet<Lumina.Excel.Sheets.Item>? _items;
        private ExcelSheet<Lumina.Excel.Sheets.ClassJob>? _classJobs;
        private ExcelSheet<Lumina.Excel.Sheets.Item> Items => _items ??= RepairMe.GameData.GetExcelSheet<Lumina.Excel.Sheets.Item>();
        private ExcelSheet<Lumina.Excel.Sheets.ClassJob> ClassJobs => _classJobs ??= RepairMe.GameData.GetExcelSheet<Lumina.Excel.Sheets.ClassJob>();

        // Derived equipment view; recomputed only when the equipment or the item-level filter changes.
        private int _viewVersion = -1;
        private int _viewMinItemLevel = -1;
        private float _viewCondition = UiConstants.DefaultConditionPercent;
        private int _viewConditionSlot;
        private SpiritbondFilterResult _spiritbondView = SpiritbondFilterResult.Empty;
        private (int Version, ushort Job, byte Level) _missingGearKey = (-1, 0, 0);
        private MissingGearResult _missingGearResult = new(false, string.Empty);

        internal PluginUi(EquipmentTracker tracker, IDalamudPluginInterface pluginInterface)
        {
            this.tracker = tracker;
            _alertFonts = new AlertFontState(pluginInterface.UiBuilder);
            _conf = Configuration.GetOrLoad();

            foreach (var overlay in CreateOverlays())
                _windows.Add(overlay);

            _settingsWindow = CreateSettingsWindow();
            _debugWindow = CreateDebugWindow();
            _windows.Add(_settingsWindow);
            _windows.Add(_debugWindow);
        }

        private bool IsUiUnlocked => _moveUiEnabled && _settingsWindow.Visible;

        private bool TestingActive => _settingsWindow.Visible && _testingMode;

        internal void OnEquipmentChanged()
        {
            RefreshEquipmentView();
            if (!TestingActive)
                UpdateLiveDtr();
        }

        private void RefreshEquipmentView()
        {
            var version = tracker.EquipmentVersion;
            var minLevel = Conf.MinSpiritbondItemLevel;
            if (version == _viewVersion && minLevel == _viewMinItemLevel)
                return;

            _viewVersion = version;
            _viewMinItemLevel = minLevel;

            var e = tracker.GetLastEquipmentData();
            _viewCondition = e?.LowestConditionPercent ?? UiConstants.DefaultConditionPercent;
            _viewConditionSlot = e?.LowestConditionSlot ?? 0;
            _spiritbondView = EquipmentAnalysis.FilterSpiritbondByItemLevel(e, minLevel, Items);
        }

        private void UpdateLiveDtr()
            => UpdateDtrBar(_viewCondition, _viewConditionSlot, _spiritbondView.Highest ?? 0f, _spiritbondView.HighestSlot,
                Conf.ShowDtrConditionLabel, Conf.ShowDtrSpiritbondLabel);

        public void Draw()
        {
            try
            {
                if (!tracker.IsActive) return;

                var resolutionId = SelectPositionProfile();
                UpdateMetrics();

                if (_currentResolutionId != resolutionId)
                {
                    _currentResolutionId = resolutionId;
                    _isDrawingFirstFrame = true;
                }

                ComputeConditionAlertState();
                ComputeMissingGearAlertState();
                ComputeSpiritbondAlertState();

                _windows.Draw();

                _isDrawingFirstFrame = false;
            }
            catch (Exception ex)
            {
                RepairMe.Log.Error(ex, "prevented GUI crash");
            }
        }

        private string SelectPositionProfile()
        {
            var (width, height) = UiFrame.ViewportSize;
            var resolutionId = $"{width}x{height}";

            if (Conf.PositionProfiles.GetValueOrDefault(resolutionId) is not { } profile)
            {
                profile = new PositionProfile { ResolutionWidth = width, ResolutionHeight = height };
                if (Conf.PositionProfiles.TryAdd(resolutionId, profile))
                {
                    _resolutionOptions.Invalidate();
                    Conf.Save();
                }
            }

            _position = profile;
            return resolutionId;
        }

        // Testing mode replaces live values while the settings window is open; moving the UI pauses its cycle.
        private void UpdateMetrics()
        {
            if (!TestingActive)
            {
                RefreshEquipmentView();
                _metrics = new DisplayMetrics(_viewCondition, _spiritbondView.Highest ?? 0f, _spiritbondView.Lowest ?? 0f,
                    _spiritbondView.Points);
                UpdateLiveDtr();
            }
            else if (!IsUiUnlocked)
            {
                _metrics = TestingModeMetrics.At(_testingTimer.Elapsed.TotalSeconds);
                UpdateDtrBar(_metrics.Condition, 0, _metrics.Spiritbond, 0, Conf.ShowDtrConditionLabel, Conf.ShowDtrSpiritbondLabel);
            }
        }

        private OverlayItem[] CreateOverlays() =>
        [
            new BarOverlayItem(this, "repairme-bar-condition",
                () => Conf.BarConditionEnabled,
                p => ref p.BarCondition,
                () => new BarStyle(Conf.BarConditionSize, Conf.BarConditionOrientation, Conf.BarConditionRounding,
                    Conf.BarConditionBorderSize, Conf.BarConditionBorderColor),
                () => SelectConditionBarState(_metrics.Condition)),

            new BarOverlayItem(this, "repairme-bar-spiritbond",
                () => Conf.BarSpiritbondEnabled,
                p => ref p.BarSpiritbond,
                () => new BarStyle(Conf.BarSpiritbondSize, Conf.BarSpiritbondOrientation, Conf.BarSpiritbondRounding,
                    Conf.BarSpiritbondBorderSize, Conf.BarSpiritbondBorderColor),
                () => SelectSpiritbondBarState(_metrics.Spiritbond)),

            new TextOverlayItem(this, "repairme-percent-condition",
                () => Conf.PercentConditionEnabled,
                p => ref p.PercentCondition,
                () => new TextOverlayContent(
                    FormatPercentText(_metrics.Condition, null, Conf.PercentConditionShowPercent, Conf.PercentConditionShowDecimals),
                    Conf.PercentConditionColor, Conf.PercentConditionBg)),

            new TextOverlayItem(this, "repairme-percent-spiritbond",
                () => Conf.PercentSpiritbondEnabled,
                p => ref p.PercentSpiritbond,
                () => new TextOverlayContent(
                    FormatPercentText(_metrics.Spiritbond, Conf.PercentSpiritbondShowMinMax ? _metrics.LeastSpiritbond : null,
                        Conf.PercentSpiritbondShowPercent, Conf.PercentSpiritbondShowDecimals),
                    Conf.PercentSpiritbondColor, Conf.PercentSpiritbondBg)),

            new TextOverlayItem(this, "repairme-alert-condition",
                () => OverlayVisibility.ShouldShowAlert(AnyConditionAlertEnabled(), HasActiveConditionAlert(), IsUiUnlocked),
                p => ref p.AlertCondition,
                () => _conditionAlertCache.IsActive
                    ? new TextOverlayContent(_conditionAlertCache.Text, _conditionAlertCache.Color, _conditionAlertCache.Background,
                        Conf.AlertConditionScale, _conditionAlertCache.ClickAction)
                    : new TextOverlayContent(Conf.AlertConditionLowText, Conf.AlertConditionLowColor, Conf.AlertConditionLowBg,
                        Conf.AlertConditionScale),
                useMinimumWindowSize: true),

            new TextOverlayItem(this, "repairme-alert-spiritbond",
                () => OverlayVisibility.ShouldShowAlert(Conf.AlertSpiritbondFullEnabled,
                    _metrics.Spiritbond >= UiConstants.SpiritbondFullThreshold, IsUiUnlocked),
                p => ref p.AlertSpiritbond,
                () => new TextOverlayContent(Conf.AlertSpiritbondFullText, Conf.AlertSpiritbondFullColor, Conf.AlertSpiritbondFullBg,
                    Conf.AlertSpiritbondFullScale, Conf.AlertSpiritbondShortcut ? OpenMateriaExtraction : null),
                useMinimumWindowSize: true),

            new TextOverlayItem(this, "repairme-condition-label",
                () => Conf.ConditionLabelEnabled,
                p => ref p.ConditionLabel,
                () => new TextOverlayContent(Conf.ConditionLabelText, Conf.ConditionLabelColor, Conf.ConditionLabelBg,
                    Conf.ConditionLabelScale)),

            new TextOverlayItem(this, "repairme-spiritbond-label",
                () => Conf.SpiritbondLabelEnabled,
                p => ref p.SpiritbondLabel,
                () => new TextOverlayContent(Conf.SpiritbondLabelText, Conf.SpiritbondLabelColor, Conf.SpiritbondLabelBg,
                    Conf.SpiritbondLabelScale)),

            new TextOverlayItem(this, "repairme-alert-missing-gear",
                () => OverlayVisibility.ShouldShowAlert(Conf.AlertMissingGearEnabled, HasMissingGearAlert(), IsUiUnlocked),
                p => ref p.AlertMissingGear,
                () => _missingGearAlertCache.IsActive
                    ? new TextOverlayContent(_missingGearAlertCache.Text, _missingGearAlertCache.Color, _missingGearAlertCache.Background,
                        Conf.AlertMissingGearScale, Conf.AlertMissingGearShortcut ? OpenRepairs : null)
                    : new TextOverlayContent(
                        Conf.AlertMissingGearText.Replace("{slot}", EquipmentConstants.SlotNames[EquipmentConstants.SlotHead]),
                        Conf.AlertMissingGearColor, Conf.AlertMissingGearBg,
                        Conf.AlertMissingGearScale, Conf.AlertMissingGearShortcut ? OpenRepairs : null),
                useMinimumWindowSize: true),
        ];

        private DeclarativeWindow CreateSettingsWindow()
        {
            var c = Conf;

            WindowItem[] header =
            [
                UiItem.SameLine(
                    UiItem.Checkbox("Move UI (pauses testing mode)##header-move", () => _moveUiEnabled, v => _moveUiEnabled = v, persist: false),
                    UiItem.Checkbox("Testing Mode##header-testing", () => _testingMode, v => _testingMode = v, persist: false),
                    UiItem.Checkbox("Hide when player is occupied##header-hide-occupied", () => c.HideUiWhenOccupied, v => c.HideUiWhenOccupied = v)),
                UiItem.Spacing(),
            ];

            WindowTab[] tabs =
            [
                UiItem.Tab("Condition",
                    UiItem.Section("Toggles", openByDefault: true,
                        UiItem.Checkbox("Show Bar##cond-bar", () => c.BarConditionEnabled, v => c.BarConditionEnabled = v),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show Percentage##cond-pct", () => c.PercentConditionEnabled, v => c.PercentConditionEnabled = v),
                            UiItem.Checkbox("Show Decimals##cond-dec", () => c.PercentConditionShowDecimals, v => c.PercentConditionShowDecimals = v),
                            UiItem.Checkbox("Show % Sign##cond-sign", () => c.PercentConditionShowPercent, v => c.PercentConditionShowPercent = v)),
                        UiItem.Checkbox("Show DTR Condition Label##cond-dtr", () => c.ShowDtrConditionLabel, v => c.ShowDtrConditionLabel = v),
                        UiItem.Checkbox("Show Condition Overlay Label##cond-label", () => c.ConditionLabelEnabled, v => c.ConditionLabelEnabled = v),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show alert when low##cond-low", () => c.AlertConditionLowEnabled, v => c.AlertConditionLowEnabled = v),
                            UiItem.Checkbox("Clicking alert opens repairs##cond-low-sc", () => c.AlertConditionLowShortcut, v => c.AlertConditionLowShortcut = v)),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show alert when critical##cond-crit", () => c.AlertConditionCriticalEnabled, v => c.AlertConditionCriticalEnabled = v),
                            UiItem.Checkbox("Clicking alert opens repairs##cond-crit-sc", () => c.AlertConditionCriticalShortcut, v => c.AlertConditionCriticalShortcut = v)),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show alert when repairable##cond-repair", () => c.AlertConditionRepairableEnabled, v => c.AlertConditionRepairableEnabled = v),
                            UiItem.Checkbox("Clicking alert opens repairs##cond-repair-sc", () => c.AlertConditionRepairableShortcut, v => c.AlertConditionRepairableShortcut = v))),
                    UiItem.Section("Text", openByDefault: false,
                        AlertTextInput("Equipment Repairable Text##cond-txt1", () => c.AlertConditionRepairableText, v => c.AlertConditionRepairableText = v),
                        AlertTextInput("Equipment Low Text##cond-txt2", () => c.AlertConditionLowText, v => c.AlertConditionLowText = v),
                        AlertTextInput("Equipment Critical Text##cond-txt3", () => c.AlertConditionCriticalText, v => c.AlertConditionCriticalText = v),
                        LabelTextInput("Condition Overlay Label Text##cond-txt4", () => c.ConditionLabelText, v => c.ConditionLabelText = v)),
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
                                c.AltCharacters[PlayerState.ContentId] = PlayerState.CharacterName + " @ " + PlayerState.HomeWorld.Value;
                        }),
                        UiItem.IconRowTable("repairMeAltChars", "Characters using the alternative thresholds",
                            UiIcon.Remove, "Shift+Click to remove from list",
                            () => c.AltCharacters
                                .Select(entry => new IconRow(entry.Key.ToString(), entry.Value, () =>
                                {
                                    if (RepairMe.Keys[Dalamud.Game.ClientState.Keys.VirtualKey.SHIFT])
                                        c.AltCharacters.Remove(entry.Key);
                                }))
                                .ToArray())),
                    UiItem.Section("Appearance Settings", openByDefault: false,
                        UiItem.Text("Positions"),
                        PositionRow("Alert Condition Position", "cond-alert-pos", p => ref p.AlertCondition),
                        PositionRow("Percentage Position", "cond-pct-pos", p => ref p.PercentCondition),
                        PositionRow("Bar Position", "cond-bar-pos", p => ref p.BarCondition),
                        PositionRow("Overlay Label Position", "cond-label-pos", p => ref p.ConditionLabel),
                        BarSizeDrag("Bar Size##cond-size", () => c.BarConditionSize, v => c.BarConditionSize = v),
                        UiItem.DragFloat("Bar Rounding##cond-round", () => c.BarConditionRounding, v => c.BarConditionRounding = v, NonNegative),
                        UiItem.DragFloat("Border Size##cond-border", () => c.BarConditionBorderSize, v => c.BarConditionBorderSize = v, NonNegative),
                        OrientationCombo("Bar Orientation##cond-orient", () => c.BarConditionOrientation, v => c.BarConditionOrientation = v),
                        UiItem.Spacing(),
                        UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                        ScaleDrag("Alert Scale##cond-scale", () => c.AlertConditionScale, v => c.AlertConditionScale = v),
                        UiItem.Spacing(),
                        UiItem.Text("Overlay Label Scale (1.0 = default, adjust to resize)"),
                        ScaleDrag("Label Scale##cond-labelscale", () => c.ConditionLabelScale, v => c.ConditionLabelScale = v),
                        UiItem.Spacing(),
                        UiItem.Text("Colors - They support transparency, including becoming fully transparent"),
                        UiItem.Grid("cond-colors", 2,
                            UiItem.Color("Percentage Color", () => c.PercentConditionColor, v => c.PercentConditionColor = v),
                            UiItem.Color("Percentage Background", () => c.PercentConditionBg, v => c.PercentConditionBg = v),
                            UiItem.Color("Bar Color", () => c.BarConditionOkColor, v => c.BarConditionOkColor = v),
                            UiItem.Color("Bar Background", () => c.BarConditionOkBackground, v => c.BarConditionOkBackground = v),
                            UiItem.Color("Bar Low Color", () => c.BarConditionLowColor, v => c.BarConditionLowColor = v),
                            UiItem.Color("Bar Low Background", () => c.BarConditionLowBackground, v => c.BarConditionLowBackground = v),
                            UiItem.Color("Bar Critical Color", () => c.BarConditionCriticalColor, v => c.BarConditionCriticalColor = v),
                            UiItem.Color("Bar Critical Background", () => c.BarConditionCriticalBackground, v => c.BarConditionCriticalBackground = v),
                            UiItem.Color("Bar Border Color", () => c.BarConditionBorderColor, v => c.BarConditionBorderColor = v),
                            UiItem.Blank(),
                            UiItem.Color("Alert Repairable Text Color", () => c.AlertConditionRepairableColor, v => c.AlertConditionRepairableColor = v),
                            UiItem.Color("Alert Repairable Background", () => c.AlertConditionRepairableBg, v => c.AlertConditionRepairableBg = v),
                            UiItem.Color("Alert Low Text Color", () => c.AlertConditionLowColor, v => c.AlertConditionLowColor = v),
                            UiItem.Color("Alert Low Background", () => c.AlertConditionLowBg, v => c.AlertConditionLowBg = v),
                            UiItem.Color("Alert Critical Text Color", () => c.AlertConditionCriticalColor, v => c.AlertConditionCriticalColor = v),
                            UiItem.Color("Alert Critical Background", () => c.AlertConditionCriticalBg, v => c.AlertConditionCriticalBg = v),
                            UiItem.Color("Condition Overlay Label Color", () => c.ConditionLabelColor, v => c.ConditionLabelColor = v),
                            UiItem.Color("Condition Overlay Label Background", () => c.ConditionLabelBg, v => c.ConditionLabelBg = v)))),
                UiItem.Tab("Spiritbond",
                    UiItem.Section("Toggles", openByDefault: true,
                        UiItem.Checkbox("Show Bar##sb-bar", () => c.BarSpiritbondEnabled, v => c.BarSpiritbondEnabled = v),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show Percentage##sb-pct", () => c.PercentSpiritbondEnabled, v => c.PercentSpiritbondEnabled = v),
                            UiItem.Checkbox("Show Decimals##sb-dec", () => c.PercentSpiritbondShowDecimals, v => c.PercentSpiritbondShowDecimals = v),
                            UiItem.Checkbox("Show % Sign##sb-sign", () => c.PercentSpiritbondShowPercent, v => c.PercentSpiritbondShowPercent = v),
                            UiItem.Checkbox("Also show least spiritbonded item##sb-minmax", () => c.PercentSpiritbondShowMinMax, v => c.PercentSpiritbondShowMinMax = v)),
                        UiItem.Checkbox("Show DTR Spiritbond Label##sb-dtr", () => c.ShowDtrSpiritbondLabel, v => c.ShowDtrSpiritbondLabel = v),
                        UiItem.Checkbox("Show Spiritbond Overlay Label##sb-label", () => c.SpiritbondLabelEnabled, v => c.SpiritbondLabelEnabled = v),
                        UiItem.SameLine(
                            UiItem.Checkbox("Show alert when full##sb-full", () => c.AlertSpiritbondFullEnabled, v => c.AlertSpiritbondFullEnabled = v),
                            UiItem.Checkbox("Clicking alert opens spiritbond##sb-full-sc", () => c.AlertSpiritbondShortcut, v => c.AlertSpiritbondShortcut = v))),
                    UiItem.Section("Text", openByDefault: false,
                        AlertTextInput("Spiritbond Full Text##sb-txt1", () => c.AlertSpiritbondFullText, v => c.AlertSpiritbondFullText = v),
                        LabelTextInput("Spiritbond Overlay Label Text##sb-txt2", () => c.SpiritbondLabelText, v => c.SpiritbondLabelText = v),
                        UiItem.Width(60, UiItem.TextInput("Min item level to track##sb-minlvl",
                            () => c.MinSpiritbondItemLevel.ToString(),
                            v =>
                            {
                                if (int.TryParse(v, out var value) && value is >= 1 and < 1000)
                                    c.MinSpiritbondItemLevel = value;
                            }, maxLength: 4, kind: TextInputKind.Digits)),
                        UiItem.Text("Enter a whole number from 1 to 999.")),
                    UiItem.Section("Appearance Settings", openByDefault: false,
                        UiItem.Text("Positions"),
                        PositionRow("Alert Position", "sb-alert-pos", p => ref p.AlertSpiritbond),
                        PositionRow("Percentage Position", "sb-pct-pos", p => ref p.PercentSpiritbond),
                        PositionRow("Overlay Label Position", "sb-label-pos", p => ref p.SpiritbondLabel),
                        PositionRow("Bar Position", "sb-bar-pos", p => ref p.BarSpiritbond),
                        BarSizeDrag("Bar Size##sb-size", () => c.BarSpiritbondSize, v => c.BarSpiritbondSize = v),
                        UiItem.DragFloat("Bar Rounding##sb-round", () => c.BarSpiritbondRounding, v => c.BarSpiritbondRounding = v, NonNegative),
                        UiItem.DragFloat("Border Size##sb-border", () => c.BarSpiritbondBorderSize, v => c.BarSpiritbondBorderSize = v, NonNegative),
                        OrientationCombo("Bar Orientation##sb-orient", () => c.BarSpiritbondOrientation, v => c.BarSpiritbondOrientation = v),
                        UiItem.Spacing(),
                        UiItem.Checkbox("Show all items in bar##sb-all", () => c.BarSpiritbondShowAllItems, v => c.BarSpiritbondShowAllItems = v),
                        UiItem.Spacing(),
                        UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                        ScaleDrag("Alert Scale##sb-scale", () => c.AlertSpiritbondFullScale, v => c.AlertSpiritbondFullScale = v),
                        UiItem.Spacing(),
                        UiItem.Text("Overlay Label Scale (1.0 = default, adjust to resize)"),
                        ScaleDrag("Label Scale##sb-labelscale", () => c.SpiritbondLabelScale, v => c.SpiritbondLabelScale = v),
                        UiItem.Spacing(),
                        UiItem.Text("Colors - They support transparency, including becoming fully transparent"),
                        UiItem.Grid("sb-colors", 2,
                            UiItem.Color("Percentage Color", () => c.PercentSpiritbondColor, v => c.PercentSpiritbondColor = v),
                            UiItem.Color("Percentage Background", () => c.PercentSpiritbondBg, v => c.PercentSpiritbondBg = v),
                            UiItem.Color("Bar Color", () => c.BarSpiritbondProgressColor, v => c.BarSpiritbondProgressColor = v),
                            UiItem.Color("Bar Background", () => c.BarSpiritbondProgressBackground, v => c.BarSpiritbondProgressBackground = v),
                            UiItem.Color("Bar Full Color", () => c.BarSpiritbondFullColor, v => c.BarSpiritbondFullColor = v),
                            UiItem.Color("Bar Full Background", () => c.BarSpiritbondFullBackground, v => c.BarSpiritbondFullBackground = v),
                            UiItem.Color("Bar Border Color", () => c.BarSpiritbondBorderColor, v => c.BarSpiritbondBorderColor = v),
                            UiItem.Color("Bar Item color", () => c.BarSpiritbondPointsColor, v => c.BarSpiritbondPointsColor = v),
                            UiItem.Color("Alert Full Text Color", () => c.AlertSpiritbondFullColor, v => c.AlertSpiritbondFullColor = v),
                            UiItem.Color("Alert Full Background", () => c.AlertSpiritbondFullBg, v => c.AlertSpiritbondFullBg = v),
                            UiItem.Color("Spiritbond Overlay Label Color", () => c.SpiritbondLabelColor, v => c.SpiritbondLabelColor = v),
                            UiItem.Color("Spiritbond Overlay Label Background", () => c.SpiritbondLabelBg, v => c.SpiritbondLabelBg = v)))),
                UiItem.Tab("Missing",
                    UiItem.Section("Toggles", openByDefault: true,
                        UiItem.Checkbox("Show alert when gear slot is empty (job-aware)##missing-tog", () => c.AlertMissingGearEnabled, v => c.AlertMissingGearEnabled = v)),
                    UiItem.Section("Text", openByDefault: false,
                        AlertTextInput("Missing Gear Alert Text (use {slot} for slot name)##missing-txt", () => c.AlertMissingGearText, v => c.AlertMissingGearText = v)),
                    UiItem.Section("Appearance Settings", openByDefault: false,
                        UiItem.Text("Positions"),
                        PositionRow("Missing Gear Alert Position", "missing-pos", p => ref p.AlertMissingGear),
                        UiItem.Spacing(),
                        UiItem.Text("Alert Scale (1.0 = default, adjust to resize)"),
                        ScaleDrag("Alert Scale##missing-scale", () => c.AlertMissingGearScale, v => c.AlertMissingGearScale = v),
                        UiItem.Spacing(),
                        UiItem.Text("Colors"),
                        UiItem.Grid("missing-colors", 2,
                            UiItem.Color("Missing Gear Color", () => c.AlertMissingGearColor, v => c.AlertMissingGearColor = v),
                            UiItem.Color("Missing Gear Background", () => c.AlertMissingGearBg, v => c.AlertMissingGearBg = v)))),
                UiItem.Tab("Other",
                    UiItem.Section("Alert Sounds", openByDefault: true,
                        UiItem.Text("SFX IDs are game sound effect IDs; 0 disables sound."),
                        UiItem.Spacing(),
                        SfxRow("Condition alert SFX", "other-sfx-condition", () => c.ConditionAlertSfx, v => c.ConditionAlertSfx = v),
                        SfxRow("Spiritbond alert SFX", "other-sfx-spiritbond", () => c.SpiritbondAlertSfx, v => c.SpiritbondAlertSfx = v),
                        SfxRow("Missing gear alert SFX", "other-sfx-missing", () => c.MissingAlertSfx, v => c.MissingAlertSfx = v),
                        UiItem.Spacing(),
                        UiItem.Button("Reset to defaults##other-sfx-reset", () =>
                        {
                            c.ConditionAlertSfx = UiConstants.DefaultAlertSfx;
                            c.SpiritbondAlertSfx = UiConstants.DefaultAlertSfx;
                            c.MissingAlertSfx = UiConstants.DefaultAlertSfx;
                        })),
                    UiItem.Section("Screen Resolution/Position", openByDefault: true,
                        UiItem.Text("If you changed your resolution and want to copy position settings from other resolution"),
                        UiItem.Text("Copy position settings from"),
                        UiItem.SameLine(
                            UiItem.Width(120, UiItem.Combo("##other-profile-source", () => _selectedProfileIndex,
                                () => _resolutionOptions.Get(Conf.PositionProfiles),
                                v => _selectedProfileIndex = v, persist: false)),
                            UiItem.Button("Copy##other-profile-copy", () => _positionCopies.Copy(SelectedProfile(), _position)),
                            UiItem.Button("Undo last copy##other-profile-undo", () => _positionCopies.Undo()))),
                    UiItem.Section("Debug", openByDefault: false,
                        UiItem.Spacing(),
                        UiItem.IconButton(UiIcon.Bug, "Open Debug Window", ToggleDebugVisibility, persist: false))),
            ];

            return new DeclarativeWindow("RepairMe Settings", header, tabs, c.Save, initialSize: new Vector2(510, 525));
        }

        private static readonly DragRange NonNegative = new(Min: 0f, Max: float.MaxValue);

        private static WindowItem AlertTextInput(string label, Func<string> get, Action<string> set)
            => UiItem.Width(180, UiItem.TextInput(label, get, set, UiConstants.AlertMessageMaximumLength));

        private static WindowItem LabelTextInput(string label, Func<string> get, Action<string> set)
            => UiItem.Width(180, UiItem.TextInput(label, get, set, UiConstants.OverlayLabelMaximumLength, TextInputKind.NoBlanks));

        private static WindowItem BarSizeDrag(string label, Func<Vector2> get, Action<Vector2> set)
            => UiItem.DragFloat2(label, get, set, new DragRange(Min: 1f, Max: float.MaxValue));

        private static WindowItem ScaleDrag(string label, Func<float> get, Action<float> set)
            => UiItem.DragFloat(label, get, set,
                new DragRange(Speed: 0.05f, Min: UiConstants.MinOverlayScale, Max: UiConstants.MaxOverlayScale, Decimals: 2));

        private static WindowItem OrientationCombo(string label, Func<BarOrientation> get, Action<BarOrientation> set)
            => UiItem.Combo(label, () => (int)get(), UiConstants.OrientationLabels, v => set((BarOrientation)v));

        /// <summary>A position drag, a reset-to-default button and a label on one line, bound to the active profile.</summary>
        private WindowItem PositionRow(string label, string id, PositionSelector position)
            => UiItem.SameLine(
                UiItem.DragFloat2("##" + id, () => position(_position), v => position(_position) = v),
                UiItem.Button($"reset##{id}-reset", () => position(_position) = position(DefaultPositions)),
                UiItem.Text(label));

        private WindowItem ThresholdSlider(string label, bool alt, bool low)
            => UiItem.SliderInt(label,
                () => low ? ConditionThresholds.For(Conf, alt).Low : ConditionThresholds.For(Conf, alt).Critical,
                v =>
                {
                    var thresholds = ConditionThresholds.For(Conf, alt);
                    (low ? thresholds.WithLow(v) : thresholds.WithCritical(v)).ApplyTo(Conf, alt);
                },
                0, ConditionThresholds.Max);

        private static WindowItem SfxRow(string label, string id, Func<uint> get, Action<uint> set)
            => UiItem.SameLine(
                UiItem.Width(80, UiItem.TextInput($"{label}##{id}",
                    () => get().ToString(),
                    v =>
                    {
                        if (uint.TryParse(v, out var parsed))
                            set(parsed);
                    },
                    maxLength: 10,
                    kind: TextInputKind.Digits)),
                UiItem.Button($"play##{id}-play", () => AlertSound.Play(get()), persist: false));

        private PositionProfile? SelectedProfile()
        {
            var keys = _resolutionOptions.Get(Conf.PositionProfiles);
            return _selectedProfileIndex >= 0 && _selectedProfileIndex < keys.Length
                ? Conf.PositionProfiles.GetValueOrDefault(keys[_selectedProfileIndex])
                : null;
        }

        private DeclarativeWindow CreateDebugWindow()
        {
            WindowTab[] tabs =
            [
                UiItem.Tab("Debug",
                    UiItem.Section("Equipment", openByDefault: true,
                        UiItem.Table("equipmentTable",
                            [
                                new TableColumn("i"),
                                new TableColumn("slot"),
                                new TableColumn("id"),
                                new TableColumn("ILvl"),
                                new TableColumn("Cond"),
                                new TableColumn("Spiritb"),
                                new TableColumn("Name", Stretch: true),
                            ],
                            () =>
                            {
                                var e = tracker.GetLastEquipmentData();
                                return e.HasValue ? BuildEquipmentDebugRows(e.Value, Items) : Array.Empty<TableRow>();
                            })),
                    UiItem.Section("Resolutions & Positions", openByDefault: false,
                        UiItem.Spacing(),
                        UiItem.Text("Resolutions & Positions"),
                        UiItem.Spacing(),
                        UiItem.Table("positionsTable",
                            [
                                new TableColumn("resolution"),
                                new TableColumn("C.Alert"),
                                new TableColumn("C.Percent"),
                                new TableColumn("C.Bar"),
                                new TableColumn("C.BarSize"),
                                new TableColumn("C.Label"),
                                new TableColumn("S.Alert"),
                                new TableColumn("S.Percent"),
                                new TableColumn("S.Bar"),
                                new TableColumn("S.BarSize"),
                                new TableColumn("S.Label"),
                                new TableColumn("M.Alert"),
                            ],
                            () => BuildPositionProfileDebugRows(
                                Conf.PositionProfiles.Values,
                                Conf.BarConditionSize,
                                Conf.BarSpiritbondSize))),
                    UiItem.Section("Player Summary", openByDefault: true,
                        UiItem.Text(() => $"Loaded: {PlayerState.IsLoaded}"),
                        UiItem.Text(() => $"Character: {PlayerInfo.GetPlayerDisplayName(PlayerState)}"),
                        UiItem.Text(() => $"Class/Job: {PlayerInfo.GetClassJobFullName(PlayerState, ClassJobs)} ({PlayerInfo.GetClassJobAbbreviation(PlayerState, ClassJobs)})"),
                        UiItem.Text(() => $"Class/Job ID: {PlayerState.ClassJob.RowId}"),
                        UiItem.Text(() => $"Level: {PlayerState.Level}"),
                        UiItem.Text(() => $"Effective Level: {PlayerState.EffectiveLevel}"),
                        UiItem.Text(() => $"Level Synced: {PlayerState.IsLevelSynced}"),
                        UiItem.Text(() => $"Entity ID: {PlayerState.EntityId}"),
                        UiItem.Text(() => $"Content ID: {PlayerState.ContentId}")),
                    UiItem.Section("System State", openByDefault: false,
                        UiItem.Text(() => $"Resolution: {_currentResolutionId}"),
                        UiItem.Text(() => $"Active: {tracker.IsActive}"),
                        UiItem.Text(() => $"PvP: {tracker.IsInPvPArea}"),
                        UiItem.Text(() => $"Occupied: {tracker.IsOccupied}"),
                        UiItem.Text(() => $"Testing Mode: {_testingMode}")),
                    UiItem.Section("Scanner Health", openByDefault: false,
                        UiItem.Text(() => DebugLine(s => $"Equipment Count: {s.EquippedSlotCount}")),
                        UiItem.Text(() => $"Equipment Updates: {tracker.EquipmentVersion}"),
                        UiItem.Text(() => DebugLine(s => $"Lowest Condition: {s.LowestCondition}")),
                        UiItem.Text(() => DebugLine(s => $"Highest Condition: {s.HighestCondition}")),
                        UiItem.Text(() => DebugLine(s => $"Lowest Spiritbond: {s.LowestSpiritbond}")),
                        UiItem.Text(() => DebugLine(s => $"Highest Spiritbond: {s.HighestSpiritbond}"))),
                    UiItem.Section("Threshold Config", openByDefault: false,
                        UiItem.Text(() => $"Low Threshold: {Conf.ThresholdConditionLow}"),
                        UiItem.Text(() => $"Critical Threshold: {Conf.ThresholdConditionCritical}"),
                        UiItem.Text(() => $"Alert Condition: {(AnyConditionAlertEnabled() ? "Enabled" : "Disabled")}"),
                        UiItem.Text(() => $"Bar Overlay: {(Conf.BarConditionEnabled ? "Enabled" : "Disabled")}"),
                        UiItem.Text(() => $"Text Overlay: {(Conf.ConditionLabelEnabled ? "Enabled" : "Disabled")}")),
                    UiItem.Section("Equipment Summary", openByDefault: false,
                        UiItem.Text(() => DebugLine(s => $"Expected Total: {s.Summary.ExpectedTotalSlots} ({PlayerInfo.GetClassJobAbbreviation(PlayerState, ClassJobs)})")),
                        UiItem.Text(() => DebugLine(s => $"Equipped: {s.Summary.Equipped}")),
                        UiItem.Text(() => DebugLine(s => $"Empty: {s.Summary.Empty}")),
                        UiItem.Text(() => DebugLine(s => $"Needing Repair: {s.Summary.NeedingRepair}")),
                        UiItem.Text(() => DebugLine(s => $"Ready for Extraction: {s.Summary.ReadyForExtraction}"))),
                    UiItem.Section("DTR Bar State", openByDefault: false,
                        UiItem.Text(() => $"DTR Visible: {_dtr.HasEntries}"),
                        UiItem.Text(() => $"Condition DTR: {_dtr.LastConditionText ?? "(null)"}"),
                        UiItem.Text(() => $"Spiritbond DTR: {_dtr.LastSpiritbondText ?? "(null)"}"))),
            ];

            return new DeclarativeWindow("RepairMe Debug", [], tabs);
        }
    }
}
