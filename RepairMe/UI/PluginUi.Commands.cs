using System;
using System.Linq;

namespace RepairMe
{
    internal partial class PluginUi
    {
        /// <summary>A boolean setting a slash command can toggle.</summary>
        private readonly record struct Setting(Func<bool> Get, Action<bool> Set);

        private Setting ConditionBar => new(() => _config.BarConditionEnabled, v => _config.BarConditionEnabled = v);
        private Setting ConditionPercent => new(() => _config.PercentConditionEnabled, v => _config.PercentConditionEnabled = v);
        private Setting ConditionLowAlert => new(() => _config.AlertConditionLowEnabled, v => _config.AlertConditionLowEnabled = v);
        private Setting ConditionCriticalAlert => new(() => _config.AlertConditionCriticalEnabled, v => _config.AlertConditionCriticalEnabled = v);
        private Setting ConditionRepairableAlert => new(() => _config.AlertConditionRepairableEnabled, v => _config.AlertConditionRepairableEnabled = v);
        private Setting SpiritbondBar => new(() => _config.BarSpiritbondEnabled, v => _config.BarSpiritbondEnabled = v);
        private Setting SpiritbondPercent => new(() => _config.PercentSpiritbondEnabled, v => _config.PercentSpiritbondEnabled = v);
        private Setting SpiritbondFullAlert => new(() => _config.AlertSpiritbondFullEnabled, v => _config.AlertSpiritbondFullEnabled = v);
        private Setting MissingGearAlert => new(() => _config.AlertMissingGearEnabled, v => _config.AlertMissingGearEnabled = v);

        internal void OnCommand(string command, string args)
        {
            var parts = args.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                ToggleSettingsVisibility();
                return;
            }

            var metric = parts[0].ToLowerInvariant();
            var element = parts.ElementAtOrDefault(1)?.ToLowerInvariant();
            var level = parts.ElementAtOrDefault(2)?.ToLowerInvariant();

            switch (metric)
            {
                case "condition":
                    HandleConditionCommand(element, level);
                    break;

                case "spiritbond":
                    HandleSpiritbondCommand(element);
                    break;

                case "missing":
                    HandleMissingGearCommand(element);
                    break;

                default:
                    RepairMe.Log.Warning($"Unknown metric: {metric}");
                    RepairMe.Chat.PrintError($"Unknown repairme metric: {metric}. Use: condition, spiritbond, missing");
                    break;
            }
        }

        internal void ToggleSettingsVisibility()
        {
            switch (_playerStatus)
            {
                case { IsOccupied: true }:
                    RepairMe.Chat.PrintError("RepairMe is hidden while occupied");
                    break;
                case { IsInPvPArea: true }:
                    RepairMe.Chat.PrintError("RepairMe is disabled while in a PvP area");
                    break;
                default:
                    _settingsWindow.ToggleVisible();
                    break;
            }
        }

        private void ToggleDebugVisibility() => _debugWindow.ToggleVisible();

        private void HandleConditionCommand(string? element, string? level)
        {
            switch (element, level)
            {
                case (null, _):
                    Toggle("Condition overlays", ConditionBar, ConditionPercent, ConditionLowAlert, ConditionCriticalAlert, ConditionRepairableAlert);
                    break;
                case ("bar", _):
                    Toggle("Condition bar", ConditionBar);
                    break;
                case ("percent", _):
                    Toggle("Condition percent", ConditionPercent);
                    break;
                case ("alert", null):
                    Toggle("Condition alerts", ConditionLowAlert, ConditionCriticalAlert, ConditionRepairableAlert);
                    break;
                case ("alert", "low"):
                    Toggle("Condition alert low", ConditionLowAlert);
                    break;
                case ("alert", "critical"):
                    Toggle("Condition alert critical", ConditionCriticalAlert);
                    break;
                case ("alert", "repairable"):
                    Toggle("Condition alert repairable", ConditionRepairableAlert);
                    break;
                case ("alert", _):
                    RepairMe.Chat.PrintError($"Unknown condition alert level: {level}. Use: low, critical, repairable");
                    break;
                default:
                    RepairMe.Chat.PrintError($"Unknown condition element: {element}. Use: bar, percent, alert");
                    break;
            }
        }

        private void HandleSpiritbondCommand(string? element)
        {
            switch (element)
            {
                case null:
                    Toggle("Spiritbond overlays", SpiritbondBar, SpiritbondPercent, SpiritbondFullAlert);
                    break;
                case "bar":
                    Toggle("Spiritbond bar", SpiritbondBar);
                    break;
                case "percent":
                    Toggle("Spiritbond percent", SpiritbondPercent);
                    break;
                case "alert":
                    Toggle("Spiritbond alert", SpiritbondFullAlert);
                    break;
                default:
                    RepairMe.Chat.PrintError($"Unknown spiritbond element: {element}. Use: bar, percent, alert");
                    break;
            }
        }

        private void HandleMissingGearCommand(string? element)
        {
            switch (element)
            {
                case null:
                    Toggle("Missing gear overlays", MissingGearAlert);
                    break;
                case "alert":
                    Toggle("Missing gear alert", MissingGearAlert);
                    break;
                default:
                    RepairMe.Chat.PrintError($"Unknown missing element: {element}. Use: alert");
                    break;
            }
        }

        /// <summary>Turns every setting off when any is on, otherwise turns them all on; then saves and reports.</summary>
        private void Toggle(string name, params Setting[] settings)
        {
            var enabled = !settings.Any(setting => setting.Get());
            foreach (var setting in settings)
                setting.Set(enabled);

            _config.Save();
            RepairMe.Chat.Print($"{name}: {(enabled ? "enabled" : "disabled")}");
        }
    }
}
