using System;

namespace RepairMe
{
    internal static class RepairMeConstants
    {
        internal static class Commands
        {
            internal const string PluginCommand = "/repairme";
        }

        internal static class Equipment
        {
            internal const int ContainerSize = 13;
            internal const float MaxConditionRawValue = 300f;
            internal const float MaxSpiritbondRawValue = 10000f;

            // Slot indices match the FFXIV equipped-items container order.
            // Keep these aligned with SlotNames.
            internal const int SlotMainHand = 0;
            internal const int SlotOffHand = 1;
            internal const int SlotHead = 2;
            internal const int SlotBody = 3;
            internal const int SlotHands = 4;
            internal const int SlotLegs = 6;
            internal const int SlotFeet = 7;
            internal const int SlotEar = 8;
            internal const int SlotNeck = 9;
            internal const int SlotBracer = 10;
            internal const int SlotRing1 = 11;
            internal const int SlotRing2 = 12;

            internal static readonly string[] SlotNames =
            {
                "Main Hand",
                "Off Hand",
                "Head",
                "Body",
                "Hands",
                "Belt",
                "Legs",
                "Feet",
                "Ear",
                "Neck",
                "Bracer",
                "Ring 1",
                "Ring 2"
            };

            internal static readonly int[] CoreExpectedSlots =
            {
                SlotMainHand,
                SlotHead,
                SlotBody,
                SlotHands,
                SlotLegs,
                SlotFeet,
                SlotEar,
                SlotNeck,
                SlotBracer,
                SlotRing1,
                SlotRing2,
            };
        }

        internal static class GameData
        {
            // ClassJobCategory RowIds for Disciples of the Land and Hand.
            internal const uint ClassJobCategoryLand = 32;
            internal const uint ClassJobCategoryHand = 33;

            // Fisher only equips an off-hand (the spearfishing gig) from this level.
            internal const uint FisherClassJobId = 18;
            internal const byte SpearfishingGigLevel = 61;
        }

        internal static class GeneralActions
        {
            // GeneralAction sheet RowIds. They are stable across patches, and the sheet has no non-localized key to look them up by.
            // If the game ever changes them, UseAction fails and the error is logged by OpenRepairs/OpenMateriaExtraction.
            internal const uint Repair = 6;
            internal const uint MateriaExtraction = 14;
        }

        internal static class Ui
        {
            internal const int AlertMessageMaximumLength = 200;
            internal const int OverlayLabelMaximumLength = 100;
            // How long a gap must persist before the missing-gear alert shows (covers job-change gear swaps).
            internal const long MissingGearGraceMs = 2000;
            internal const float BarPointSize = 1f;
            internal const float DefaultConditionPercent = 100f;
            internal const int ProgressLabelPadding = 5;
            internal const int SpiritbondFullThreshold = 100;
            internal const float MinOverlayScale = 0.1f;
            internal const float MaxOverlayScale = 3.0f;
            internal const uint DefaultAlertSfx = 39;
            internal const string WindowSystemName = "RepairMe";
            internal static readonly float[] EmptyPoints = Array.Empty<float>();
            internal static readonly string[] OrientationLabels =
            {
                "Left to right",
                "Right to left",
                "Top to bottom",
                "Bottom to top",
            };
        }

        internal static class Scanner
        {
            // Minimum interval between equipment scans. 500ms balances responsiveness vs CPU usage.
            internal const int ThrottleIntervalMs = 500;
        }
    }
}
