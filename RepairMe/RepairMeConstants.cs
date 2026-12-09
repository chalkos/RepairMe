using System.Numerics;
using Dalamud.Bindings.ImGui;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace RepairMe
{
    /// <summary>
    /// Every constant in the plugin. A value lives here only when it cannot be computed from another one;
    /// derived values are written as expressions of the values they come from. The project imports this class
    /// with a global <c>using static</c>, so code refers to a constant as <c>Group.Name</c>. The RepairMe.Analyzers
    /// project reports constants and numeric literals declared anywhere else.
    /// </summary>
    internal static class RepairMeConstants
    {
        internal static class Plugin
        {
            internal const string Name = "RepairMe";
            internal const string Command = "/repairme";
        }

        internal static class Equipment
        {
            // Raw per-item values the game reports at 100%. Condition can exceed it; spiritbond is capped at it.
            internal const float FullConditionRaw = 30000f;
            internal const float FullSpiritbondRaw = 10000f;
            internal const float FullPercent = 100f;
            internal const float ConditionRawPerPercent = FullConditionRaw / FullPercent;
            internal const float SpiritbondRawPerPercent = FullSpiritbondRaw / FullPercent;

            // High-quality items report their base item id plus this offset.
            internal const uint HighQualityItemIdOffset = 1_000_000u;

            // Slot indices are the game's equipped-items container order. The soul crystal is the last slot;
            // it holds no condition or spiritbond, so every slot before it is gear.
            internal const int SlotMainHand = (int)RaptureGearsetModule.GearsetItemIndex.MainHand;
            internal const int SlotOffHand = (int)RaptureGearsetModule.GearsetItemIndex.OffHand;
            internal const int SlotHead = (int)RaptureGearsetModule.GearsetItemIndex.Head;
            internal const int SlotBody = (int)RaptureGearsetModule.GearsetItemIndex.Body;
            internal const int SlotHands = (int)RaptureGearsetModule.GearsetItemIndex.Hands;
            internal const int SlotLegs = (int)RaptureGearsetModule.GearsetItemIndex.Legs;
            internal const int SlotFeet = (int)RaptureGearsetModule.GearsetItemIndex.Feet;
            internal const int SlotEar = (int)RaptureGearsetModule.GearsetItemIndex.Ears;
            internal const int SlotNeck = (int)RaptureGearsetModule.GearsetItemIndex.Neck;
            internal const int SlotBracer = (int)RaptureGearsetModule.GearsetItemIndex.Wrists;
            internal const int SlotRing1 = (int)RaptureGearsetModule.GearsetItemIndex.RingRight;
            internal const int SlotRing2 = (int)RaptureGearsetModule.GearsetItemIndex.RingLeft;
            internal const int SlotSoulCrystal = (int)RaptureGearsetModule.GearsetItemIndex.SoulStone;
            internal const int GearSlotCount = SlotSoulCrystal;
            internal const int ContainerSize = SlotSoulCrystal + 1;

            // Indexed by slot; the belt (index 5) has no constant because the plugin does not track it.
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
                "Ring 2",
                "Soul Crystal"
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

        internal static class Jobs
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
            // If the game ever changes them, UseAction fails and GameActions logs the error.
            internal const uint Repair = 6;
            internal const uint MateriaExtraction = 14;
        }

        internal static class Scanner
        {
            // Minimum interval between equipment scans. 500ms balances responsiveness vs CPU usage.
            internal const int ThrottleIntervalMs = 500;
            // How long a cached GameMain.IsInPvPArea() result is reused.
            internal const int PvPCheckIntervalMs = 500;
        }

        internal static class Settings
        {
            internal const int Version = 2;
            internal const uint DefaultAlertSfx = 39;
            internal const int MinItemLevel = 1;
            internal const int MaxItemLevel = 999;
            internal const int AlertTextMaxLength = 200;
            internal const int LabelTextMaxLength = 100;
            internal const float MinOverlayScale = 0.1f;
            internal const float MaxOverlayScale = 3.0f;
            // Overlay scale drag step; alert fonts are cached per step.
            internal const float OverlayScaleStep = 0.05f;
            internal static readonly Vector4 DefaultBarBackground = new(0.29f, 0.29f, 0.29f, 0.54f);
        }

        internal static class Alerts
        {
            // How long a gap must persist before the missing-gear alert shows (covers job-change gear swaps).
            internal const long MissingGearGraceMs = 2000;
            internal const string SlotPlaceholder = "{slot}";
            internal const string DefaultMissingGearText = "Equipment missing: " + SlotPlaceholder;
        }

        internal static class TestingMode
        {
            internal const float CycleSeconds = 15f;
            internal const float HoldSeconds = 2f;
            // Spiritbond runs this fraction ahead of the cycle so it starts above zero.
            internal const float SpiritbondLead = 0.01f;
            // The least spiritbonded item is shown at this fraction of the highest.
            internal const float LeastSpiritbondRatio = 0.3f;
            internal static readonly float[] SpiritbondPoints = [0f, 0.2f, 0.25f, 0.4f, 0.5f, 0f, 0.7f, 0.8f, 0.81f, 0.82f, 0.83f, 0.9f];
        }

        internal static class Overlay
        {
            internal const ImGuiWindowFlags WindowFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse |
                                                          ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.AlwaysAutoResize |
                                                          ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoDocking;
            internal const float EditingBorderSize = 3f;
            internal static readonly Vector4 EditingBorderColor = new(1f, 0f, 0f, 1f);
            internal static readonly Vector4 EditingBackground = new(1f, 0f, 0f, 0.3f);
            internal const float DragThresholdPixels = 5f;
            internal const float BarPointSize = 1f;
            internal const int LabelPadding = 5;
            internal const float LabelRounding = 5f;
            // Each scale builds its own font atlas, so the cache is capped (LRU).
            internal const int MaxFontHandles = 12;
        }

        internal static class Layout
        {
            // Widths are in characters of the current font, so they follow Dalamud's font size.
            internal const float DragChars = 9f;
            internal const float IconColumnChars = 3f;
            internal const int DefaultTextInputLength = 1000;
            // Characters wide by lines tall.
            internal static readonly Vector2 SettingsInitialCharsByLines = new(57, 25);
            // Text inputs fill the row but never get narrower than this.
            internal const float TextInputMinChars = 20f;
            internal const float ProfileComboChars = 13f;
            internal const float SfxInputChars = 9f;
            internal const float ItemLevelInputChars = 7f;
        }
    }
}
