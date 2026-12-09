namespace RepairMe
{
    /// <summary>One scan of the equipped items: raw per-slot values plus their 0-100 percentage extremes.</summary>
    internal readonly struct EquipmentData
    {
        public readonly uint[] Id;
        public readonly ushort[] Condition;
        public readonly ushort[] Spiritbond;
        /// <summary>0-100 per slot; -1 for an empty slot.</summary>
        public readonly float[] SpiritbondPercents;
        public readonly float LowestConditionPercent;
        public readonly int LowestConditionSlot;
        public readonly float HighestConditionPercent;
        public readonly int HighestConditionSlot;
        public readonly float LowestSpiritbondPercent;
        public readonly int LowestSpiritbondSlot;
        public readonly float HighestSpiritbondPercent;
        public readonly int HighestSpiritbondSlot;

        public EquipmentData(uint[] idValues, ushort[] conditionValues, ushort[] spiritbondValues)
        {
            Id = (uint[])idValues.Clone();
            Condition = (ushort[])conditionValues.Clone();
            Spiritbond = (ushort[])spiritbondValues.Clone();
            SpiritbondPercents = new float[Equipment.ContainerSize];

            float lowestCondition = ushort.MaxValue;
            float highestCondition = 0f;
            float lowestSpiritbond = Equipment.FullSpiritbondRaw;
            float highestSpiritbond = 0f;
            var lowestSlot = 0;
            var highestConditionSlot = 0;
            var lowestSbSlot = 0;
            var highestSbSlot = 0;
            bool hasItems = false;

            for (var i = 0; i < Equipment.ContainerSize; i++)
            {
                if (Id[i] == 0 || i >= Equipment.GearSlotCount)
                {
                    SpiritbondPercents[i] = -1;
                    continue;
                }

                hasItems = true;
                SpiritbondPercents[i] = spiritbondValues[i] / Equipment.SpiritbondRawPerPercent;

                if (lowestCondition > Condition[i]) { lowestCondition = Condition[i]; lowestSlot = i; }
                if (highestCondition < Condition[i]) { highestCondition = Condition[i]; highestConditionSlot = i; }
                if (highestSpiritbond < spiritbondValues[i]) { highestSpiritbond = spiritbondValues[i]; highestSbSlot = i; }
                if (lowestSpiritbond > spiritbondValues[i]) { lowestSpiritbond = spiritbondValues[i]; lowestSbSlot = i; }
            }

            LowestConditionPercent = hasItems ? lowestCondition / Equipment.ConditionRawPerPercent : Equipment.FullPercent;
            LowestConditionSlot = hasItems ? lowestSlot : 0;
            HighestConditionPercent = hasItems ? highestCondition / Equipment.ConditionRawPerPercent : Equipment.FullPercent;
            HighestConditionSlot = hasItems ? highestConditionSlot : 0;
            HighestSpiritbondPercent = hasItems ? highestSpiritbond / Equipment.SpiritbondRawPerPercent : 0f;
            HighestSpiritbondSlot = hasItems ? highestSbSlot : 0;
            LowestSpiritbondPercent = hasItems ? lowestSpiritbond / Equipment.SpiritbondRawPerPercent : Equipment.FullPercent;
            LowestSpiritbondSlot = hasItems ? lowestSbSlot : 0;
        }
    }
}
