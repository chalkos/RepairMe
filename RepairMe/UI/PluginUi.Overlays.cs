using System;
using System.Numerics;

namespace RepairMe
{
    internal partial class PluginUi : IOverlayHost
    {
        private readonly OverlayDragState _drag = new();
        private readonly OverlayFonts _overlayFonts;

        bool IOverlayHost.UnlockedUiMode => IsUiUnlocked;
        bool IOverlayHost.IsDrawingFirstFrame => _isDrawingFirstFrame;
        PositionProfile IOverlayHost.Positions => _position;
        OverlayDragState IOverlayHost.Drag => _drag;
        OverlayFonts IOverlayHost.Fonts => _overlayFonts;
        void IOverlayHost.SaveConfiguration() => _config.Save();

        private OverlayItem[] CreateOverlays() =>
        [
            new BarOverlayItem(this, "repairme-bar-condition",
                () => _config.BarConditionEnabled,
                p => ref p.BarCondition,
                () => new BarStyle(_config.BarConditionSize, _config.BarConditionOrientation, _config.BarConditionRounding,
                    _config.BarConditionBorderSize, _config.BarConditionBorderColor),
                () => SelectConditionBarState(_metrics.Condition)),

            new BarOverlayItem(this, "repairme-bar-spiritbond",
                () => _config.BarSpiritbondEnabled,
                p => ref p.BarSpiritbond,
                () => new BarStyle(_config.BarSpiritbondSize, _config.BarSpiritbondOrientation, _config.BarSpiritbondRounding,
                    _config.BarSpiritbondBorderSize, _config.BarSpiritbondBorderColor),
                () => SelectSpiritbondBarState(_metrics.Spiritbond)),

            new TextOverlayItem(this, "repairme-percent-condition",
                () => _config.PercentConditionEnabled,
                p => ref p.PercentCondition,
                () => new TextOverlayContent(
                    FormatPercentText(_metrics.Condition, null, _config.PercentConditionShowPercent, _config.PercentConditionShowDecimals),
                    _config.PercentConditionColor, _config.PercentConditionBg)),

            new TextOverlayItem(this, "repairme-percent-spiritbond",
                () => _config.PercentSpiritbondEnabled,
                p => ref p.PercentSpiritbond,
                () => new TextOverlayContent(
                    FormatPercentText(_metrics.Spiritbond, _config.PercentSpiritbondShowMinMax ? _metrics.LeastSpiritbond : null,
                        _config.PercentSpiritbondShowPercent, _config.PercentSpiritbondShowDecimals),
                    _config.PercentSpiritbondColor, _config.PercentSpiritbondBg)),

            AlertOverlay("repairme-alert-condition", p => ref p.AlertCondition,
                AnyConditionAlertEnabled, () => _conditionAlert,
                () => new TextOverlayContent(_config.AlertConditionLowText, _config.AlertConditionLowColor, _config.AlertConditionLowBg),
                () => _config.AlertConditionScale,
                () => ConditionAlertClick(_conditionAlert.Kind)),

            AlertOverlay("repairme-alert-spiritbond", p => ref p.AlertSpiritbond,
                () => _config.AlertSpiritbondFullEnabled, () => _spiritbondAlert,
                () => new TextOverlayContent(_config.AlertSpiritbondFullText, _config.AlertSpiritbondFullColor, _config.AlertSpiritbondFullBg),
                () => _config.AlertSpiritbondFullScale,
                () => _config.AlertSpiritbondShortcut ? GameActions.OpenMateriaExtraction : null),

            new TextOverlayItem(this, "repairme-condition-label",
                () => _config.ConditionLabelEnabled,
                p => ref p.ConditionLabel,
                () => new TextOverlayContent(_config.ConditionLabelText, _config.ConditionLabelColor, _config.ConditionLabelBg,
                    _config.ConditionLabelScale)),

            new TextOverlayItem(this, "repairme-spiritbond-label",
                () => _config.SpiritbondLabelEnabled,
                p => ref p.SpiritbondLabel,
                () => new TextOverlayContent(_config.SpiritbondLabelText, _config.SpiritbondLabelColor, _config.SpiritbondLabelBg,
                    _config.SpiritbondLabelScale)),

            AlertOverlay("repairme-alert-missing-gear", p => ref p.AlertMissingGear,
                () => _config.AlertMissingGearEnabled, () => _missingGearAlert,
                () => new TextOverlayContent(
                    AlertEvaluator.FormatMissingGearText(_config.AlertMissingGearText, Equipment.SlotNames[Equipment.SlotHead]),
                    _config.AlertMissingGearColor, _config.AlertMissingGearBg),
                () => _config.AlertMissingGearScale,
                () => _config.AlertMissingGearShortcut ? GameActions.OpenRepairs : null),
        ];

        /// <summary>
        /// An alert overlay shows the active alert, or a preview while the UI is unlocked so it can be placed.
        /// Clicks are offered only while the alert is active.
        /// </summary>
        private TextOverlayItem AlertOverlay(string windowName, PositionSelector position, Func<bool> enabled,
            Func<AlertState> alert, Func<TextOverlayContent> preview, Func<float> scale, Func<Action?> click)
            => new(this, windowName,
                () => alert().IsVisible(enabled(), IsUiUnlocked),
                position,
                () =>
                {
                    var current = alert();
                    return current.IsActive
                        ? new TextOverlayContent(current.Text, current.Color, current.Background, scale(), click())
                        : preview() with { Scale = scale() };
                },
                useMinimumWindowSize: true);

        private BarState SelectConditionBarState(float conditionValue)
        {
            var (color, background) = ConditionThresholds.For(_config, IsAlt()).Classify(conditionValue) switch
            {
                ConditionBand.Critical => (_config.BarConditionCriticalColor, _config.BarConditionCriticalBackground),
                ConditionBand.Low => (_config.BarConditionLowColor, _config.BarConditionLowBackground),
                _ => (_config.BarConditionOkColor, _config.BarConditionOkBackground),
            };

            return new BarState(conditionValue / Equipment.FullPercent, color, background, Array.Empty<float>(), Vector4.Zero);
        }

        private BarState SelectSpiritbondBarState(float spiritbondValue)
        {
            var full = spiritbondValue >= Equipment.FullPercent;
            return new BarState(spiritbondValue / Equipment.FullPercent,
                full ? _config.BarSpiritbondFullColor : _config.BarSpiritbondProgressColor,
                full ? _config.BarSpiritbondFullBackground : _config.BarSpiritbondProgressBackground,
                _config.BarSpiritbondShowAllItems ? _metrics.SpiritbondPoints : Array.Empty<float>(),
                _config.BarSpiritbondPointsColor);
        }

        internal static string FormatPercentText(float value, float? extraValue, bool showSign, bool showDecimals)
        {
            string Format(float v) => showSign && showDecimals ? $"{v:F2}%"
                : showSign ? $"{Math.Floor(v):F0}%"
                : showDecimals ? $"{v:F2}"
                : $"{Math.Floor(v):F0}";

            string text = Format(value);

            if (extraValue != null)
                text = Format(extraValue.Value) + " / " + text;

            return text;
        }
    }
}
