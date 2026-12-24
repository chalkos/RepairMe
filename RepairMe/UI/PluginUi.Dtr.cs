using System;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace RepairMe
{
    internal partial class PluginUi
    {
        /// <summary>
        /// Holds DTR bar entry state for the plugin UI. Encapsulates entry references,
        /// last-known text/slot caches, and a <see cref="HasEntries"/> helper.
        /// </summary>
        private sealed class DtrState
        {
            public IDtrBarEntry? ConditionEntry { get; set; }
            public IDtrBarEntry? SpiritbondEntry { get; set; }
            public string? LastConditionText { get; set; }
            public int LastConditionSlot { get; set; } = -1;
            public string? LastSpiritbondText { get; set; }
            public int LastSpiritbondSlot { get; set; } = -1;

            public (int Pct, int Slot, bool Label) ConditionKey { get; set; }
            public (int Pct, int Slot, bool Label) SpiritbondKey { get; set; }

            public bool HasEntries => ConditionEntry != null && SpiritbondEntry != null;

            public void RemoveEntries()
            {
                ConditionEntry?.Remove();
                ConditionEntry = null;
                SpiritbondEntry?.Remove();
                SpiritbondEntry = null;
                LastConditionText = null;
                LastConditionSlot = -1;
                LastSpiritbondText = null;
                LastSpiritbondSlot = -1;
            }
        }

        private readonly DtrState _dtr = new();

        private void UpdateLiveDtr()
            => UpdateDtrBar(_viewCondition, _viewConditionSlot, _spiritbondView.Highest ?? 0f, _spiritbondView.HighestSlot,
                _config.ShowDtrConditionLabel, _config.ShowDtrSpiritbondLabel);

        private void UpdateDtrBar(float lowestConditionPct, int conditionSlot, float highestSpiritbondPct, int spiritbondSlot, bool showConditionLabel, bool showSpiritbondLabel)
        {
            if (!_dtr.HasEntries && !_config.DtrConditionEnabled && !_config.DtrSpiritbondEnabled) return;
            EnsureDtrEntries();
            if (!_dtr.HasEntries) return;

            var dtr = _dtr;
            if (dtr.ConditionEntry!.Shown != _config.DtrConditionEnabled)
                dtr.ConditionEntry.Shown = _config.DtrConditionEnabled;
            if (dtr.SpiritbondEntry!.Shown != _config.DtrSpiritbondEnabled)
                dtr.SpiritbondEntry.Shown = _config.DtrSpiritbondEnabled;

            var condPct = FloorPercent(lowestConditionPct, float.MaxValue);
            var sbPct = FloorPercent(highestSpiritbondPct, Equipment.FullPercent);

            // Cheap early-out so this can be called every frame without formatting strings.
            if (dtr.LastConditionText != null && dtr.LastSpiritbondText != null
                && dtr.ConditionKey == (condPct, conditionSlot, showConditionLabel)
                && dtr.SpiritbondKey == (sbPct, spiritbondSlot, showSpiritbondLabel))
                return;

            var condPctStr = $"{condPct}%";
            var sbPctStr = $"{sbPct}%";
            var condText = showConditionLabel ? $"Condition: {condPctStr}" : condPctStr;
            var sbText = showSpiritbondLabel ? $"Spiritbond: {sbPctStr}" : sbPctStr;

            if (dtr.LastConditionText != condText || dtr.LastConditionSlot != conditionSlot)
            {
                dtr.ConditionEntry!.Text = condText;
                dtr.ConditionEntry!.Tooltip = new SeStringBuilder()
                    .AddText($"{GetEquipmentSlotName(conditionSlot)}: {condPctStr}")
                    .Build();
                dtr.LastConditionText = condText;
                dtr.LastConditionSlot = conditionSlot;
            }

            if (dtr.LastSpiritbondText != sbText || dtr.LastSpiritbondSlot != spiritbondSlot)
            {
                dtr.SpiritbondEntry!.Text = sbText;
                dtr.SpiritbondEntry!.Tooltip = new SeStringBuilder()
                    .AddText($"{GetEquipmentSlotName(spiritbondSlot)}: {sbPctStr}")
                    .Build();
                dtr.LastSpiritbondText = sbText;
                dtr.LastSpiritbondSlot = spiritbondSlot;
            }

            dtr.ConditionKey = (condPct, conditionSlot, showConditionLabel);
            dtr.SpiritbondKey = (sbPct, spiritbondSlot, showSpiritbondLabel);
        }

        /// <summary>Floors like the overlays do, so 99.6% never reads as 100%.</summary>
        internal static int FloorPercent(float value, float max)
            => (int)MathF.Floor(Math.Clamp(value, 0f, max));

        private static string GetEquipmentSlotName(int slot)
            => slot >= 0 && slot < Equipment.SlotNames.Length
                ? Equipment.SlotNames[slot]
                : $"slot{slot}";

        private void EnsureDtrEntries()
        {
            if (_dtr.HasEntries) return;
            _dtr.ConditionEntry = RepairMe.DtrBar.Get($"{Plugin.Name} Condition");
            _dtr.ConditionEntry.Text = "Condition: --%";
            _dtr.ConditionEntry.Tooltip = new SeStringBuilder()
                .AddText("Lowest equipped gear condition: --%")
                .Build();

            _dtr.SpiritbondEntry = RepairMe.DtrBar.Get($"{Plugin.Name} Spiritbond");
            _dtr.SpiritbondEntry.Text = "Spiritbond: --%";
            _dtr.SpiritbondEntry.Tooltip = new SeStringBuilder()
                .AddText("Highest equipped gear spiritbond: --%")
                .Build();
        }
    }
}
