using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Lumina.Excel;

namespace RepairMe
{
    internal partial class PluginUi
    {
        // Cache for Lumina lookups: item ID -> (itemLevel, itemName).
        // Item data is static per ID, so entries never need invalidating.
        private readonly Dictionary<uint, (string ItemLevel, string ItemName)> _luminaCache = new();

        private DeclarativeWindow CreateDebugWindow()
        {
            WindowTab[] tabs =
            [
                UiItem.Tab("Debug",
                    UiItem.Section("Equipment", openByDefault: true,
                        UiItem.Table("debug-equipment",
                            [
                                new TableColumn("i"),
                                new TableColumn("slot"),
                                new TableColumn("id"),
                                new TableColumn("ILvl"),
                                new TableColumn("Cond"),
                                new TableColumn("Spiritb"),
                                new TableColumn("Name", Stretch: true),
                            ],
                            () =>
                            {
                                var e = _tracker.GetLastEquipmentData();
                                return e.HasValue ? BuildEquipmentDebugRows(e.Value, Items) : Array.Empty<TableRow>();
                            })),
                    UiItem.Section("Resolutions & Positions", openByDefault: false,
                        UiItem.Spacing(),
                        UiItem.Text("Resolutions & Positions"),
                        UiItem.Spacing(),
                        UiItem.Table("debug-positions",
                            [
                                new TableColumn("resolution"),
                                new TableColumn("C.Alert"),
                                new TableColumn("C.Percent"),
                                new TableColumn("C.Bar"),
                                new TableColumn("C.BarSize"),
                                new TableColumn("C.Label"),
                                new TableColumn("S.Alert"),
                                new TableColumn("S.Percent"),
                                new TableColumn("S.Bar"),
                                new TableColumn("S.BarSize"),
                                new TableColumn("S.Label"),
                                new TableColumn("M.Alert"),
                            ],
                            () => BuildPositionProfileDebugRows(
                                _config.PositionProfiles.Values,
                                _config.BarConditionSize,
                                _config.BarSpiritbondSize))),
                    UiItem.Section("Player Summary", openByDefault: true,
                        UiItem.Text(() => $"Loaded: {PlayerState.IsLoaded}"),
                        UiItem.Text(() => $"Character: {PlayerInfo.GetPlayerDisplayName(PlayerState)}"),
                        UiItem.Text(() => $"Class/Job: {PlayerInfo.GetClassJobFullName(PlayerState, ClassJobs)} ({PlayerInfo.GetClassJobAbbreviation(PlayerState, ClassJobs)})"),
                        UiItem.Text(() => $"Class/Job ID: {PlayerState.ClassJob.RowId}"),
                        UiItem.Text(() => $"Level: {PlayerState.Level}"),
                        UiItem.Text(() => $"Effective Level: {PlayerState.EffectiveLevel}"),
                        UiItem.Text(() => $"Level Synced: {PlayerState.IsLevelSynced}"),
                        UiItem.Text(() => $"Entity ID: {PlayerState.EntityId}"),
                        UiItem.Text(() => $"Content ID: {PlayerState.ContentId}")),
                    UiItem.Section("System State", openByDefault: false,
                        UiItem.Text(() => $"Resolution: {_currentResolutionId}"),
                        UiItem.Text(() => $"Active: {_playerStatus.IsActive}"),
                        UiItem.Text(() => $"PvP: {_playerStatus.IsInPvPArea}"),
                        UiItem.Text(() => $"Occupied: {_playerStatus.IsOccupied}"),
                        UiItem.Text(() => $"Testing Mode: {_testingMode}"),
                        UiItem.Text(() => $"Game UI Hidden: {RepairMe.GameGui.GameUiHidden}"),
                        UiItem.Text(() => $"Gpose: {RepairMe.ClientState.IsGPosing}"),
                        UiItem.Text(() => $"Active Condition Flags: {ActiveConditionFlags()}")),
                    UiItem.Section("Scanner Health", openByDefault: false,
                        UiItem.Text(() => $"Equipped Container Size: {EquipmentScanner.GetEquippedContainerSize()?.ToString() ?? "N/A"} (0 indexed list)"),
                        UiItem.Text(() => DebugLine(s => $"Equipment Count: {s.EquippedSlotCount}")),
                        UiItem.Text(() => $"Equipment Updates: {_tracker.EquipmentVersion}"),
                        UiItem.Text(() => DebugLine(s => $"Lowest Condition: {s.LowestCondition}")),
                        UiItem.Text(() => DebugLine(s => $"Highest Condition: {s.HighestCondition}")),
                        UiItem.Text(() => DebugLine(s => $"Lowest Spiritbond: {s.LowestSpiritbond}")),
                        UiItem.Text(() => DebugLine(s => $"Highest Spiritbond: {s.HighestSpiritbond}"))),
                    UiItem.Section("Threshold Config", openByDefault: false,
                        UiItem.Text(() => $"Low Threshold: {_config.ThresholdConditionLow}"),
                        UiItem.Text(() => $"Critical Threshold: {_config.ThresholdConditionCritical}"),
                        UiItem.Text(() => $"Alert Condition: {(AnyConditionAlertEnabled() ? "Enabled" : "Disabled")}"),
                        UiItem.Text(() => $"Bar Overlay: {(_config.BarConditionEnabled ? "Enabled" : "Disabled")}"),
                        UiItem.Text(() => $"Text Overlay: {(_config.ConditionLabelEnabled ? "Enabled" : "Disabled")}")),
                    UiItem.Section("Equipment Summary", openByDefault: false,
                        UiItem.Text(() => DebugLine(s => $"Expected Total: {s.Summary.ExpectedTotalSlots} ({PlayerInfo.GetClassJobAbbreviation(PlayerState, ClassJobs)})")),
                        UiItem.Text(() => DebugLine(s => $"Equipped: {s.Summary.Equipped}")),
                        UiItem.Text(() => DebugLine(s => $"Empty: {s.Summary.Empty}")),
                        UiItem.Text(() => DebugLine(s => $"Needing Repair: {s.Summary.NeedingRepair}")),
                        UiItem.Text(() => DebugLine(s => $"Ready for Extraction: {s.Summary.ReadyForExtraction}"))),
                    UiItem.Section("DTR Bar State", openByDefault: false,
                        UiItem.Text(() => $"Condition Visible: {_dtr.ConditionVisible}"),
                        UiItem.Text(() => $"Spiritbond Visible: {_dtr.SpiritbondVisible}"),
                        UiItem.Text(() => $"Condition DTR: {_dtr.LastConditionText ?? "(null)"}"),
                        UiItem.Text(() => $"Spiritbond DTR: {_dtr.LastSpiritbondText ?? "(null)"}"))),
            ];

            return new DeclarativeWindow($"{Plugin.Name} Debug", [], tabs);
        }

        private TableRow[] BuildEquipmentDebugRows(EquipmentData equipmentData,
            ExcelSheet<Lumina.Excel.Sheets.Item> itemSheet)
        {
            var rows = new List<TableRow>(Equipment.ContainerSize);
            for (int slotIndex = 0; slotIndex < Equipment.ContainerSize; slotIndex++)
            {
                var rawItemId = equipmentData.Id[slotIndex];
                string itemLevel;
                string itemName;

                if (rawItemId == 0 || !_luminaCache.TryGetValue(rawItemId, out var cached))
                {
                    (itemLevel, itemName) = GetEquipmentDebugItemInfo(rawItemId, itemSheet);
                    if (rawItemId != 0)
                    {
                        _luminaCache[rawItemId] = (itemLevel, itemName);
                    }
                }
                else
                {
                    itemLevel = cached.ItemLevel;
                    itemName = cached.ItemName;
                }

                rows.Add(new TableRow(new[]
                {
                    slotIndex.ToString(),
                    Equipment.SlotNames[slotIndex],
                    rawItemId.ToString(),
                    itemLevel,
                    $"{(equipmentData.Condition[slotIndex] / Equipment.ConditionRawPerPercent):F2}",
                    $"{(equipmentData.Spiritbond[slotIndex] / Equipment.SpiritbondRawPerPercent):F2}",
                    itemName,
                }));
            }

            return rows.ToArray();
        }

        private static TableRow[] BuildPositionProfileDebugRows(IEnumerable<PositionProfile> profiles,
            Vector2 conditionBarSize, Vector2 spiritbondBarSize)
        {
            var rows = new List<TableRow>();
            foreach (var profile in profiles)
            {
                rows.Add(new TableRow(new[]
                {
                    profile.Id,
                    FormatDebugPosition(profile.AlertCondition),
                    FormatDebugPosition(profile.PercentCondition),
                    FormatDebugPosition(profile.BarCondition),
                    FormatDebugPosition(conditionBarSize),
                    FormatDebugPosition(profile.ConditionLabel),
                    FormatDebugPosition(profile.AlertSpiritbond),
                    FormatDebugPosition(profile.PercentSpiritbond),
                    FormatDebugPosition(profile.BarSpiritbond),
                    FormatDebugPosition(spiritbondBarSize),
                    FormatDebugPosition(profile.SpiritbondLabel),
                    FormatDebugPosition(profile.AlertMissingGear),
                }));
            }

            return rows.ToArray();
        }

        private static (string ItemLevel, string ItemName) GetEquipmentDebugItemInfo(uint rawItemId,
            ExcelSheet<Lumina.Excel.Sheets.Item> itemSheet)
        {
            if (rawItemId == 0)
                return ("0", "Unknown");

            var itemRow = itemSheet.GetRowOrDefault(EquipmentAnalysis.NormalizeItemId(rawItemId));
            if (itemRow is not { RowId: > 0 } validItem)
                return ("N/A", "Unknown");

            return ($"{(int)validItem.LevelItem.RowId}", $"{validItem.Name}");
        }

        private static string ActiveConditionFlags()
        {
            var active = new List<string>();
            for (var flag = 0; flag < RepairMe.Conditions.MaxEntries; flag++)
                if (RepairMe.Conditions[flag])
                    active.Add($"{Enum.GetName(typeof(ConditionFlag), flag) ?? "Unknown"}({flag})");

            return active.Count == 0 ? "(none)" : string.Join(", ", active);
        }

        private static string FormatDebugPosition(Vector2 value)
            => $"{value.X}x{value.Y}";

        private readonly record struct DebugEquipmentSummary(
            int EquippedSlotCount,
            EquipmentSummary Summary,
            string LowestCondition,
            string HighestCondition,
            string LowestSpiritbond,
            string HighestSpiritbond);

        private int _debugSummaryFrame = -1;
        private DebugEquipmentSummary? _debugSummary;

        // The debug window shows many lines from one summary; build it once per frame.
        private string DebugLine(Func<DebugEquipmentSummary, string> format)
        {
            var frame = UiFrame.Number;
            if (frame != _debugSummaryFrame)
            {
                _debugSummaryFrame = frame;
                var e = _tracker.GetLastEquipmentData();
                _debugSummary = e.HasValue ? GetDebugEquipmentSummary(e.Value) : null;
            }

            return _debugSummary is { } summary ? format(summary) : "N/A";
        }

        private DebugEquipmentSummary GetDebugEquipmentSummary(EquipmentData equipmentData)
        {
            ushort classJobId = (ushort)PlayerState.ClassJob.RowId;
            byte level = (byte)PlayerState.Level;
            float lowThresholdPercent = ConditionThresholds.For(_config, IsAlt()).Low;

            bool offHandExpected = EquipmentAnalysis.ResolveOffHandExpected(equipmentData, classJobId, level, Items, ClassJobs, OffHandUnlocks);
            int equippedSlotCount = EquipmentAnalysis.GetExpectedEquippedSlotCount(equipmentData, offHandExpected);
            EquipmentSummary summary = EquipmentAnalysis.GetEquipmentSummary(equipmentData, offHandExpected, lowThresholdPercent);
            string lowestCondition = $"{equipmentData.LowestConditionPercent:F2} ({Equipment.SlotNames[equipmentData.LowestConditionSlot]})";
            string highestCondition = $"{equipmentData.HighestConditionPercent:F2} ({Equipment.SlotNames[equipmentData.HighestConditionSlot]})";
            string lowestSpiritbond = $"{equipmentData.LowestSpiritbondPercent:F2} ({Equipment.SlotNames[equipmentData.LowestSpiritbondSlot]})";
            string highestSpiritbond = $"{equipmentData.HighestSpiritbondPercent:F2} ({Equipment.SlotNames[equipmentData.HighestSpiritbondSlot]})";

            return new DebugEquipmentSummary(equippedSlotCount, summary, lowestCondition, highestCondition, lowestSpiritbond, highestSpiritbond);
        }
    }
}
