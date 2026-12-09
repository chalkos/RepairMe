using System;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace RepairMe
{
    internal static class AlertSound
    {
        /// <summary>Plays a game sound effect by its SFX id; 0 plays nothing.</summary>
        internal static unsafe void Play(uint sfxId)
        {
            if (sfxId == 0)
                return;

            try
            {
                UIGlobals.PlaySoundEffect(sfxId);
            }
            catch (Exception e)
            {
                RepairMe.Log.Error(e, $"Could not play sound effect {sfxId}");
            }
        }
    }
}
