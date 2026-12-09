using System;
using UiConstants = RepairMe.RepairMeConstants.Ui;

namespace RepairMe
{
    /// <summary>Values the overlays show: percentages are 0-100, spiritbond points are 0-1 bar fractions.</summary>
    internal readonly record struct DisplayMetrics(float Condition, float Spiritbond, float LeastSpiritbond, float[] SpiritbondPoints)
    {
        internal static DisplayMetrics Initial => new(UiConstants.DefaultConditionPercent, 0f, 0f, Array.Empty<float>());
    }

    /// <summary>
    /// Synthetic metrics for testing mode: condition falls from 100 to 0 while spiritbond rises to 100 over one cycle,
    /// then both hold their end values before the cycle repeats.
    /// </summary>
    internal static class TestingModeMetrics
    {
        internal const float CycleSeconds = 15f;
        internal const float HoldSeconds = 2f;

        private static readonly float[] Points = [0f, 0.2f, 0.25f, 0.4f, 0.5f, 0f, 0.7f, 0.8f, 0.81f, 0.82f, 0.83f, 0.9f];

        internal static DisplayMetrics At(double elapsedSeconds)
        {
            var cyclePosition = (float)(elapsedSeconds % (CycleSeconds + HoldSeconds));
            var progress = cyclePosition >= CycleSeconds ? 1f : cyclePosition / CycleSeconds;
            var spiritbond = Math.Min((progress + 0.01f) * 100f, 100f);
            return new DisplayMetrics((1f - progress) * 100f, spiritbond, spiritbond * 0.3f, Points);
        }
    }
}
