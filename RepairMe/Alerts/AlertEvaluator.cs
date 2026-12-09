namespace RepairMe
{
    /// <summary>Evaluates the condition, missing-gear and spiritbond alerts and tracks when each changes.</summary>
    internal sealed class AlertEvaluator
    {
        private AlertKind _lastConditionAlertKind = AlertKind.Normal;
        private AlertKind _lastMissingGearAlertKind = AlertKind.Normal;
        private AlertKind _lastSpiritbondAlertKind = AlertKind.Normal;
        private readonly long _missingGearGraceMs;
        private long _missingGearSinceMs = -1;
        private ushort _lastMissingGearJobId;

        internal AlertEvaluator(long missingGearGraceMs = Alerts.MissingGearGraceMs)
            => _missingGearGraceMs = missingGearGraceMs;

        internal AlertState EvaluateCondition(float condition, bool isAlt, Configuration conf)
        {
            var newKind = GetConditionAlertKind(condition, isAlt, conf);
            var changed = newKind != _lastConditionAlertKind;

            _lastConditionAlertKind = newKind;
            return BuildConditionAlert(newKind, conf, changed);
        }

        /// <summary>Active while the alert is enabled and the highest spiritbond (0-100) has reached full.</summary>
        internal AlertState EvaluateSpiritbond(float spiritbond, Configuration conf)
        {
            var newKind = conf.AlertSpiritbondFullEnabled && spiritbond >= Equipment.FullPercent
                ? AlertKind.Alert
                : AlertKind.Normal;
            var changed = newKind != _lastSpiritbondAlertKind;
            _lastSpiritbondAlertKind = newKind;

            return newKind == AlertKind.Alert
                ? new AlertState(true, newKind, conf.AlertSpiritbondFullText,
                    conf.AlertSpiritbondFullColor, conf.AlertSpiritbondFullBg, changed)
                : AlertState.Inactive(changed);
        }

        /// <summary>
        /// Evaluates the missing-gear alert, holding a raw "missing" result back until it has persisted for the grace
        /// period. After a job change the new job's expected slots are known before the equipment scan catches up with
        /// the gear swap, so a raw result is briefly wrong. The grace restarts whenever the job changes.
        /// </summary>
        internal AlertState EvaluateMissingGear(MissingGearResult rawMissingGear, ushort classJobId, long nowMs, Configuration conf)
        {
            var missingGear = DebounceMissingGear(rawMissingGear, classJobId, nowMs);
            if (!missingGear.IsMissing)
            {
                var changed = _lastMissingGearAlertKind != AlertKind.Normal;
                _lastMissingGearAlertKind = AlertKind.Normal;
                return AlertState.Inactive(changed);
            }

            var changedToAlert = _lastMissingGearAlertKind != AlertKind.Alert;
            _lastMissingGearAlertKind = AlertKind.Alert;
            return new AlertState(
                true,
                AlertKind.Alert,
                FormatMissingGearText(conf.AlertMissingGearText, missingGear.SlotText),
                conf.AlertMissingGearColor,
                conf.AlertMissingGearBg,
                changedToAlert);
        }

        /// <summary>Replaces the slot placeholder in the configured text, falling back to a default text when it is empty.</summary>
        internal static string FormatMissingGearText(string configuredText, string slotName)
        {
            var text = string.IsNullOrEmpty(configuredText) ? Alerts.DefaultMissingGearText : configuredText;
            return text.Replace(Alerts.SlotPlaceholder, slotName);
        }

        private MissingGearResult DebounceMissingGear(MissingGearResult raw, ushort classJobId, long nowMs)
        {
            if (classJobId != _lastMissingGearJobId)
            {
                _lastMissingGearJobId = classJobId;
                _missingGearSinceMs = -1;
            }

            if (!raw.IsMissing)
            {
                _missingGearSinceMs = -1;
                return raw;
            }

            if (_missingGearSinceMs < 0)
                _missingGearSinceMs = nowMs;

            return nowMs - _missingGearSinceMs < _missingGearGraceMs ? new MissingGearResult(false, string.Empty) : raw;
        }

        private static AlertKind GetConditionAlertKind(float condition, bool isAlt, Configuration conf)
            => ConditionThresholds.For(conf, isAlt).Classify(condition) switch
            {
                ConditionBand.Critical when conf.AlertConditionCriticalEnabled => AlertKind.Critical,
                ConditionBand.Low when conf.AlertConditionLowEnabled => AlertKind.Alert,
                ConditionBand.Worn when conf.AlertConditionRepairableEnabled => AlertKind.Repairable,
                _ => AlertKind.Normal,
            };

        private static AlertState BuildConditionAlert(AlertKind kind, Configuration conf, bool changed) => kind switch
        {
            AlertKind.Critical => new AlertState(true, kind, conf.AlertConditionCriticalText,
                conf.AlertConditionCriticalColor, conf.AlertConditionCriticalBg, changed),
            AlertKind.Alert => new AlertState(true, kind, conf.AlertConditionLowText,
                conf.AlertConditionLowColor, conf.AlertConditionLowBg, changed),
            AlertKind.Repairable => new AlertState(true, kind, conf.AlertConditionRepairableText,
                conf.AlertConditionRepairableColor, conf.AlertConditionRepairableBg, changed),
            _ => AlertState.Inactive(changed),
        };
    }
}
