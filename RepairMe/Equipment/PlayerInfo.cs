using System;
using Dalamud.Plugin.Services;
using Lumina.Excel;
using GameDataConstants = RepairMe.RepairMeConstants.GameData;

namespace RepairMe
{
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
        /// Land and hand jobs always carry an off-hand tool; every other job expects one when its main-hand item allows it.
        /// </summary>
        internal static bool IsOffHandExpected(uint classJobId, uint classJobCategoryId, byte level, uint mainHandItemId, Func<uint, bool> allowsOffHand)
        {
            if (classJobId == GameDataConstants.FisherClassJobId)
                return level >= GameDataConstants.SpearfishingGigLevel;

            if (classJobCategoryId is GameDataConstants.ClassJobCategoryLand or GameDataConstants.ClassJobCategoryHand)
                return true;

            return mainHandItemId != 0 && allowsOffHand(EquipmentAnalysis.NormalizeItemId(mainHandItemId));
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
