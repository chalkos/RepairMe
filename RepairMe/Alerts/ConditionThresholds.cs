using System;

namespace RepairMe
{
    /// <summary>Where a condition percentage falls relative to the configured thresholds.</summary>
    internal enum ConditionBand
    {
        Full,
        Worn,
        Low,
        Critical,
    }

    /// <summary>Low and critical condition thresholds (0-100); Low is kept above Critical.</summary>
    internal readonly record struct ConditionThresholds(int Low, int Critical)
    {
        internal static int Max => (int)Equipment.FullPercent;

        internal static ConditionThresholds For(Configuration conf, bool isAlt)
            => isAlt
                ? new(conf.ThresholdConditionLowAlt, conf.ThresholdConditionCriticalAlt)
                : new(conf.ThresholdConditionLow, conf.ThresholdConditionCritical);

        internal void ApplyTo(Configuration conf, bool isAlt)
        {
            if (isAlt)
                (conf.ThresholdConditionLowAlt, conf.ThresholdConditionCriticalAlt) = (Low, Critical);
            else
                (conf.ThresholdConditionLow, conf.ThresholdConditionCritical) = (Low, Critical);
        }

        internal ConditionBand Classify(float condition)
            => condition <= Critical ? ConditionBand.Critical
                : condition <= Low ? ConditionBand.Low
                : condition < Max ? ConditionBand.Worn
                : ConditionBand.Full;

        internal ConditionThresholds WithLow(int low)
            => this with { Low = Math.Clamp(low, Math.Min(Critical + 1, Max), Max) };

        internal ConditionThresholds WithCritical(int critical)
            => this with { Critical = Math.Clamp(critical, 0, Math.Max(Low - 1, 0)) };
    }
}
