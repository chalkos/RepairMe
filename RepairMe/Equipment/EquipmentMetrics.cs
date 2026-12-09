using System;

namespace RepairMe
{
    /// <summary>Gear values the overlays show: percentages are 0-100, spiritbond points are 0-1 bar fractions.</summary>
    internal readonly record struct EquipmentMetrics(float Condition, float Spiritbond, float LeastSpiritbond, float[] SpiritbondPoints)
    {
        internal static EquipmentMetrics Initial => new(Equipment.FullPercent, 0f, 0f, Array.Empty<float>());
    }

    /// <summary>
    /// Synthetic metrics for testing mode: condition falls from full to empty while spiritbond rises to full over one
    /// cycle, then both hold their end values before the cycle repeats.
    /// </summary>
    internal static class TestingModeMetrics
    {
        internal static EquipmentMetrics At(double elapsedSeconds)
        {
            var cyclePosition = (float)(elapsedSeconds % (TestingMode.CycleSeconds + TestingMode.HoldSeconds));
            var progress = cyclePosition >= TestingMode.CycleSeconds ? 1f : cyclePosition / TestingMode.CycleSeconds;
            var spiritbond = Math.Min((progress + TestingMode.SpiritbondLead) * Equipment.FullPercent,
                Equipment.FullPercent);
            return new EquipmentMetrics((1f - progress) * Equipment.FullPercent, spiritbond,
                spiritbond * TestingMode.LeastSpiritbondRatio, TestingMode.SpiritbondPoints);
        }
    }
}
