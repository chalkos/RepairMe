using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;

namespace RepairMe
{
    [Serializable]
    public class PositionProfile
    {
        public int ResolutionWidth = 0;
        public int ResolutionHeight = 0;
        public string Id => $"{ResolutionWidth}x{ResolutionHeight}";

        public Vector2 PercentCondition = new(50, 50);
        public Vector2 AlertCondition = new(250, 50);
        public Vector2 AlertMissingGear = new(250, 200);
        public Vector2 BarCondition = new(50, 100);
        public Vector2 ConditionLabel = new(50, 75);

        public Vector2 BarSpiritbond = new(50, 150);
        public Vector2 PercentSpiritbond = new(250, 150);
        public Vector2 AlertSpiritbond = new(50, 200);
        public Vector2 SpiritbondLabel = new(250, 100);

        public void CopyFrom(PositionProfile other)
        {
            PercentCondition = other.PercentCondition;
            AlertCondition = other.AlertCondition;
            AlertMissingGear = other.AlertMissingGear;
            BarCondition = other.BarCondition;
            ConditionLabel = other.ConditionLabel;
            BarSpiritbond = other.BarSpiritbond;
            PercentSpiritbond = other.PercentSpiritbond;
            AlertSpiritbond = other.AlertSpiritbond;
            SpiritbondLabel = other.SpiritbondLabel;
        }

        // Pre-1.1 positions: read from old configs only (never written back), then folded into AlertCondition.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Vector2? AlertLowCondition;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Vector2? AlertCriticalCondition;

        internal void MigrateLegacyAlertPositions()
        {
            if (AlertLowCondition.HasValue || AlertCriticalCondition.HasValue)
                AlertCondition = AlertLowCondition ?? AlertCriticalCondition!.Value;

            AlertLowCondition = null;
            AlertCriticalCondition = null;
        }
    }

    /// <summary>Copies positions between profiles and undoes the most recent copy into the profile it overwrote.</summary>
    internal sealed class PositionCopyHistory
    {
        private PositionProfile? _undoTarget;
        private readonly PositionProfile _undoPositions = new();

        internal bool CanUndo => _undoTarget != null;

        /// <summary>Returns false, leaving the undo state untouched, when there is nothing to copy.</summary>
        internal bool Copy(PositionProfile? source, PositionProfile target)
        {
            if (source == null || ReferenceEquals(source, target))
                return false;

            _undoPositions.CopyFrom(target);
            _undoTarget = target;
            target.CopyFrom(source);
            return true;
        }

        internal bool Undo()
        {
            if (_undoTarget == null)
                return false;

            _undoTarget.CopyFrom(_undoPositions);
            _undoTarget = null;
            return true;
        }
    }

    /// <summary>
    /// Caches the position profile names shown in the settings combo so the list is not rebuilt every frame.
    /// The cache refreshes when the profile count changes or <see cref="Invalidate"/> is called.
    /// </summary>
    internal sealed class ResolutionOptionsCache
    {
        private string[] _options = Array.Empty<string>();
        private int _count = -1;

        internal string[] Get(Dictionary<string, PositionProfile> profiles)
        {
            if (_count != profiles.Count)
            {
                _options = profiles.Keys.ToArray();
                _count = _options.Length;
            }

            return _options;
        }

        internal void Invalidate() => _count = -1;
    }
}
