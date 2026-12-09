using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Lumina.Excel;

namespace RepairMe
{
    /// <summary>
    /// The lowest level at which an off-hand tool unlocks for the job category of a main-hand tool, read from the Item sheet
    /// once per category.
    /// </summary>
    internal sealed class OffHandUnlockLevels(ExcelSheet<Lumina.Excel.Sheets.Item> items)
    {
        private readonly Dictionary<uint, int> _byCategory = new();

        /// <summary>The unlock level, or <see cref="int.MaxValue"/> when the item or its off-hand tools are unknown.</summary>
        public int For(uint mainHandItemId)
        {
            if (items.GetRowOrDefault(mainHandItemId) is not { RowId: > 0 } mainHand || mainHand.ClassJobCategory.RowId == 0)
                return int.MaxValue;

            var category = mainHand.ClassJobCategory.RowId;
            if (!_byCategory.TryGetValue(category, out var level))
                _byCategory[category] = level = items
                    .Where(item => item.ClassJobCategory.RowId == category && item.EquipSlotCategory.ValueNullable is { OffHand: 1 })
                    .Select(item => (int)item.LevelEquip)
                    .DefaultIfEmpty(int.MaxValue)
                    .Min();

            return level;
        }
    }

    /// <summary>
    /// Player state helpers used by equipment checks and debug display.
    /// </summary>
    internal static class PlayerInfo
    {
        internal static string GetPlayerDisplayName(IPlayerState playerState)
        {
            if (!playerState.IsLoaded)
                return "N/A";

            return $"{playerState.CharacterName} @ {playerState.CurrentWorld.Value.Name}";
        }

        /// <summary>Localized abbreviation from the ClassJob sheet, falling back to the name for the abbreviation-less Adventurer row.</summary>
        internal static string GetClassJobAbbreviation(uint classJobId, ExcelSheet<Lumina.Excel.Sheets.ClassJob> classJobs)
        {
            if (classJobs.GetRowOrDefault(classJobId) is not { } row)
                return "Unknown";

            var abbreviation = row.Abbreviation.ExtractText();
            return abbreviation.Length > 0 ? abbreviation : row.Name.ExtractText();
        }

        internal static string GetClassJobAbbreviation(IPlayerState playerState, ExcelSheet<Lumina.Excel.Sheets.ClassJob> classJobs)
        {
            return GetClassJobAbbreviation(playerState.ClassJob.RowId, classJobs);
        }

        internal static string GetClassJobFullName(IPlayerState playerState, ExcelSheet<Lumina.Excel.Sheets.ClassJob> classJobs)
        {
            if (!playerState.IsLoaded)
                return "N/A";

            var classJobRow = classJobs.GetRowOrDefault(playerState.ClassJob.RowId);
            return classJobRow is { RowId: > 0 } validClassJob
                ? CapitalizeFirst($"{validClassJob.Name}")
                : "Unknown";
        }

        /// <summary>
        /// Land and hand jobs expect an off-hand tool once their level reaches the lowest level that tool unlocks at;
        /// every other job expects one when its main-hand item allows it. Neither expects one without a main-hand item.
        /// </summary>
        internal static bool IsOffHandExpected(bool isLandOrHand, byte level, uint mainHandItemId, Func<uint, bool> allowsOffHand, Func<uint, int> offHandUnlockLevelOf)
        {
            if (mainHandItemId == 0)
                return false;

            var normalizedMainHand = EquipmentAnalysis.NormalizeItemId(mainHandItemId);
            return isLandOrHand ? level >= offHandUnlockLevelOf(normalizedMainHand) : allowsOffHand(normalizedMainHand);
        }

        /// <summary>Whether an item's equip slot category permits an off-hand item (false when the item is unknown).</summary>
        internal static Func<uint, bool> OffHandAllowedLookup(ExcelSheet<Lumina.Excel.Sheets.Item> sheet)
            => normalizedItemId =>
            {
                var itemRow = sheet.GetRowOrDefault(normalizedItemId);
                return itemRow is { RowId: > 0 } item && item.EquipSlotCategory.ValueNullable is { OffHand: >= 0 };
            };

        private static string CapitalizeFirst(string value)
        {
            return string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
        }
    }
}
