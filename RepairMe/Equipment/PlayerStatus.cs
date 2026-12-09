using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace RepairMe
{
    /// <summary>Whether the player is in a state where the plugin's UI should show.</summary>
    internal sealed class PlayerStatus
    {
        private readonly Configuration _config;
        private static IPlayerState PlayerState => RepairMe.PlayerState;

        public PlayerStatus(Configuration config) => _config = config;

        public bool IsActive => IsLoggedIn
                                && PlayerState.IsLoaded
                                && !IsLoading
                                && !IsInPvPArea
                                && !IsOccupied;

        public bool IsOccupied => _config.HideUiWhenOccupied && (
            RepairMe.Conditions[ConditionFlag.Occupied]
            || RepairMe.Conditions[ConditionFlag.OccupiedInCutSceneEvent]
            || RepairMe.Conditions[ConditionFlag.WatchingCutscene]
            || RepairMe.Conditions[ConditionFlag.OccupiedSummoningBell]
            || RepairMe.Conditions[ConditionFlag.OccupiedInQuestEvent]
            || RepairMe.Conditions[ConditionFlag.Occupied38]
            || RepairMe.Conditions[ConditionFlag.OccupiedInEvent]);

        // Cached with cooldown to avoid excessive GameMain.IsInPvPArea() calls each tick.
        // GameMain.IsInPvPArea() is cheap but caching reduces redundant interop calls.
        private DateTime _lastPvPCheckTime;
        private bool _lastPvPCheckValue;
        public bool IsInPvPArea
        {
            get
            {
                var now = DateTime.UtcNow;
                if (now - _lastPvPCheckTime > TimeSpan.FromMilliseconds(Scanner.PvPCheckIntervalMs))
                {
                    _lastPvPCheckValue = GameMain.IsInPvPArea();
                    _lastPvPCheckTime = now;
                }
                return _lastPvPCheckValue;
            }
        }

        private bool IsLoggedIn => RepairMe.ClientState.IsLoggedIn;
        private bool IsLoading => RepairMe.Conditions[ConditionFlag.BetweenAreas]
                                  || RepairMe.Conditions[ConditionFlag.BetweenAreas51];
    }
}
