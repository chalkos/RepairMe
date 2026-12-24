using System;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;

namespace RepairMe
{
    internal partial class PluginUi
    {
        internal sealed class DtrState
        {
            public DtrState(Configuration config, IDtrBarEntry condition, IDtrBarEntry spiritbond)
            {
                ConditionEntry = condition;
                SpiritbondEntry = spiritbond;

                // Seed the opt-in defaults once. Dalamud owns visibility after that.
                if (config.DtrVisibilityInitialized) return;
                condition.UserHidden = true;
                spiritbond.UserHidden = true;
                config.DtrVisibilityInitialized = true;
                config.Save();
            }

            public IDtrBarEntry ConditionEntry { get; }
            public IDtrBarEntry SpiritbondEntry { get; }
            public bool ConditionVisible
            {
                get => !ConditionEntry.UserHidden;
                set => ConditionEntry.UserHidden = !value;
            }

            public bool SpiritbondVisible
            {
                get => !SpiritbondEntry.UserHidden;
                set => SpiritbondEntry.UserHidden = !value;
            }

            public string? LastConditionText { get; set; }
            public int LastConditionSlot { get; set; } = -1;
            public string? LastSpiritbondText { get; set; }
            public int LastSpiritbondSlot { get; set; } = -1;

            public (int Pct, int Slot, bool Label) ConditionKey { get; set; }
            public (int Pct, int Slot, bool Label) SpiritbondKey { get; set; }

            public void RemoveEntries()
            {
                ConditionEntry.Remove();
                SpiritbondEntry.Remove();
            }
        }

        private void UpdateLiveDtr()
            => UpdateDtrBar(_viewCondition, _viewConditionSlot, _spiritbondView.Highest ?? 0f, _spiritbondView.HighestSlot,
                _config.ShowDtrConditionLabel, _config.ShowDtrSpiritbondLabel);

        private void UpdateDtrBar(float lowestConditionPct, int conditionSlot, float highestSpiritbondPct, int spiritbondSlot, bool showConditionLabel, bool showSpiritbondLabel)
        {
            var dtr = _dtr;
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
                dtr.ConditionEntry.Text = condText;
                dtr.ConditionEntry.Tooltip = new SeStringBuilder()
                    .AddText($"{GetEquipmentSlotName(conditionSlot)}: {condPctStr}")
                    .Build();
                dtr.LastConditionText = condText;
                dtr.LastConditionSlot = conditionSlot;
            }

            if (dtr.LastSpiritbondText != sbText || dtr.LastSpiritbondSlot != spiritbondSlot)
            {
                dtr.SpiritbondEntry.Text = sbText;
                dtr.SpiritbondEntry.Tooltip = new SeStringBuilder()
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
    }
}
