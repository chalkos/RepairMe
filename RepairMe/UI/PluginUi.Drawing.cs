using System;
using System.Numerics;
using UiConstants = RepairMe.RepairMeConstants.Ui;

namespace RepairMe
{
    internal partial class PluginUi : IOverlayHost
    {
        bool IOverlayHost.UnlockedUiMode => IsUiUnlocked;
        bool IOverlayHost.IsDrawingFirstFrame => _isDrawingFirstFrame;
        PositionProfile IOverlayHost.Positions => _position;
        OverlayDragState IOverlayHost.Drag => _drag;
        AlertFontState IOverlayHost.Fonts => _alertFonts;
        void IOverlayHost.SaveConfiguration() => Conf.Save();

        private BarState SelectConditionBarState(float conditionValue)
        {
            var (color, background) = ConditionThresholds.For(Conf, IsAlt()).Classify(conditionValue) switch
            {
                ConditionBand.Critical => (Conf.BarConditionCriticalColor, Conf.BarConditionCriticalBackground),
                ConditionBand.Low => (Conf.BarConditionLowColor, Conf.BarConditionLowBackground),
                _ => (Conf.BarConditionOkColor, Conf.BarConditionOkBackground),
            };

            return new BarState(conditionValue / 100f, color, background, UiConstants.EmptyPoints, Vector4.Zero);
        }

        private BarState SelectSpiritbondBarState(float spiritbondValue)
        {
            var full = spiritbondValue >= UiConstants.SpiritbondFullThreshold;
            return new BarState(spiritbondValue / 100f,
                full ? Conf.BarSpiritbondFullColor : Conf.BarSpiritbondProgressColor,
                full ? Conf.BarSpiritbondFullBackground : Conf.BarSpiritbondProgressBackground,
                Conf.BarSpiritbondShowAllItems ? _metrics.SpiritbondPoints : UiConstants.EmptyPoints,
                Conf.BarSpiritbondPointsColor);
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
