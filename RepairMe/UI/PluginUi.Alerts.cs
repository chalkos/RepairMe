using System;

namespace RepairMe
{
    internal partial class PluginUi
    {
        private readonly AlertEvaluator _alertEvaluator = new();
        private AlertState _conditionAlert = AlertState.Inactive();
        private AlertState _missingGearAlert = AlertState.Inactive();
        private AlertState _spiritbondAlert = AlertState.Inactive();

        private (int Version, ushort Job, byte Level) _missingGearKey = (-1, 0, 0);
        private MissingGearResult _missingGearResult = new(false, string.Empty);

        private bool IsAlt() => _config.AltCharacters.ContainsKey(PlayerState.ContentId);

        private bool AnyConditionAlertEnabled()
            => _config.AlertConditionLowEnabled || _config.AlertConditionCriticalEnabled || _config.AlertConditionRepairableEnabled;

        /// <summary>Evaluates every alert for this frame and plays each alert's sound as it becomes active.</summary>
        private void UpdateAlerts()
        {
            _conditionAlert = PlaySoundOnActivation(
                _alertEvaluator.EvaluateCondition(_metrics.Condition, IsAlt(), _config), _config.ConditionAlertSfx);
            _missingGearAlert = PlaySoundOnActivation(EvaluateMissingGear(), _config.MissingAlertSfx);
            _spiritbondAlert = PlaySoundOnActivation(
                _alertEvaluator.EvaluateSpiritbond(_metrics.Spiritbond, _config), _config.SpiritbondAlertSfx);
        }

        private static AlertState PlaySoundOnActivation(AlertState alert, uint sfxId)
        {
            if (alert.Changed && alert.IsActive)
                GameActions.PlaySound(sfxId);
            return alert;
        }

        private AlertState EvaluateMissingGear()
        {
            if (!_config.AlertMissingGearEnabled || !PlayerState.IsLoaded)
                return _alertEvaluator.EvaluateMissingGear(new MissingGearResult(false, string.Empty), 0, Environment.TickCount64, _config);

            var classJobId = (ushort)PlayerState.ClassJob.RowId;
            var level = (byte)PlayerState.Level;
            var key = (_tracker.EquipmentVersion, classJobId, level);
            if (key != _missingGearKey)
            {
                _missingGearKey = key;
                var equipment = _tracker.GetLastEquipmentData();
                var offHandExpected = EquipmentAnalysis.ResolveOffHandExpected(equipment, classJobId, level, Items, ClassJobs, OffHandUnlocks);
                _missingGearResult = EquipmentAnalysis.GetMissingGear(equipment, offHandExpected);
            }

            return _alertEvaluator.EvaluateMissingGear(_missingGearResult, classJobId, Environment.TickCount64, _config);
        }

        private Action? ConditionAlertClick(AlertKind kind) => kind switch
        {
            AlertKind.Critical when _config.AlertConditionCriticalShortcut => GameActions.OpenRepairs,
            AlertKind.Alert when _config.AlertConditionLowShortcut => GameActions.OpenRepairs,
            AlertKind.Repairable when _config.AlertConditionRepairableShortcut => GameActions.OpenRepairs,
            _ => null,
        };
    }
}
