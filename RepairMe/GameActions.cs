using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace RepairMe
{
    /// <summary>Direct game calls through FFXIVClientStructs. Failures are logged, never thrown.</summary>
    internal static class GameActions
    {
        /// <summary>Plays a game sound effect by its SFX id; 0 plays nothing.</summary>
        internal static unsafe void PlaySound(uint sfxId)
        {
            if (sfxId == 0)
                return;

            try
            {
                UIGlobals.PlaySoundEffect(sfxId);
            }
            catch (Exception ex)
            {
                RepairMe.Log.Error(ex, $"Failed to play sound effect {sfxId}");
            }
        }

        internal static void OpenRepairs() => UseGeneralAction(GeneralActions.Repair, "repair");

        internal static void OpenMateriaExtraction() => UseGeneralAction(GeneralActions.MateriaExtraction, "materia extraction");

        private static unsafe void UseGeneralAction(uint actionId, string name)
        {
            try
            {
                ActionManager.Instance()->UseAction(ActionType.GeneralAction, actionId);
            }
            catch (Exception ex)
            {
                RepairMe.Log.Error(ex, $"Failed to use general action {name}");
            }
        }
    }
}
