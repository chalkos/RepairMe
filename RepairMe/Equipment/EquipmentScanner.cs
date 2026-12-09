using System;
using System.Diagnostics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace RepairMe
{
    internal unsafe class EquipmentScanner : IDisposable
    {
        internal Action<EquipmentData>? NotificationTarget { get; set; }

        private readonly ushort[] _conditionValues;
        private readonly ushort[] _spiritbondValues;
        private readonly uint[] _idValues;

        private readonly Stopwatch _scanTimer;
        private long _lastScanElapsedMs;
        private bool _isScanning;

        public EquipmentData BuildEquipmentData => new(_idValues, _conditionValues, _spiritbondValues);

        internal static int? GetEquippedContainerSize()
        {
            var manager = InventoryManager.Instance();
            var container = manager == null ? null : manager->GetInventoryContainer(InventoryType.EquippedItems);
            return container == null ? null : (int)container->Size;
        }

        public EquipmentScanner()
        {
            _scanTimer = Stopwatch.StartNew();
            _lastScanElapsedMs = 0;
            _conditionValues = new ushort[Equipment.ContainerSize];
            _spiritbondValues = new ushort[Equipment.ContainerSize];
            _idValues = new uint[Equipment.ContainerSize];

            // ClientState lifecycle subscriptions are owned by the constructor/Dispose,
            // while Framework.Update scan subscriptions are owned by Enable/DisableScanning.
            RepairMe.ClientState.Login += ClientStateOnLogin;
            RepairMe.ClientState.Logout += ClientStateOnLogout;
            RepairMe.ClientState.EnterPvP += DisableScanning;
            RepairMe.ClientState.LeavePvP += EnableScanning;

            EnableScanning();
        }

        public void Dispose()
        {
            RepairMe.Framework.Update -= GetConditionInfo;
            _isScanning = false;

            RepairMe.ClientState.Login -= ClientStateOnLogin;
            RepairMe.ClientState.Logout -= ClientStateOnLogout;
            RepairMe.ClientState.EnterPvP -= DisableScanning;
            RepairMe.ClientState.LeavePvP -= EnableScanning;

            NotificationTarget = null;
        }

        private void ClientStateOnLogin() => EnableScanning();

        private void ClientStateOnLogout(int _, int realmId) => DisableScanning(); // realmId unused but signature required by event delegate

        private void EnableScanning()
        {
            if (_isScanning) return; // Prevent duplicate scan subscriptions

            RepairMe.Framework.Update += GetConditionInfo;
            _isScanning = true;
        }

        private void DisableScanning()
        {
            if (!_isScanning) return;

            RepairMe.Framework.Update -= GetConditionInfo;
            _isScanning = false;

            // Note: Do NOT unsubscribe from ClientState events here.
            // They must remain subscribed so that EnableScanning/DisableScanning
            // can be triggered on login/logout/PvP transitions.
        }

        private void GetConditionInfo(IFramework framework)
        {
            var elapsedMs = _scanTimer.ElapsedMilliseconds;
            if (elapsedMs - _lastScanElapsedMs < Scanner.ThrottleIntervalMs) return;
            _lastScanElapsedMs = elapsedMs;

            // Re-fetch equipmentInventoryItem pointer each scan to avoid stale pointer issues
            var inventoryManager = InventoryManager.Instance();
            if (inventoryManager == null) return;
            var equippedContainer = inventoryManager->GetInventoryContainer(InventoryType.EquippedItems);
            if (equippedContainer == null) return;
            var inventoryItem = equippedContainer->GetInventorySlot(0);
            if (inventoryItem == null) return;

            var isUpdate = false;
            for (var i = 0; i < Equipment.ContainerSize; i++, inventoryItem++)
            {
                // Null check on pointer before accessing members
                if (inventoryItem == null) continue;
                
                isUpdate |= ApplySlot(_idValues, _conditionValues, _spiritbondValues, i,
                    inventoryItem->ItemId, inventoryItem->Condition, inventoryItem->SpiritbondOrCollectability);
            }

            if (isUpdate)
                NotificationTarget?.Invoke(BuildEquipmentData);
        }

        /// <summary>Stores one scanned slot into the cached arrays; returns true when the slot changed.</summary>
        internal static bool ApplySlot(uint[] ids, ushort[] conditions, ushort[] spiritbonds, int slot,
            uint itemId, ushort condition, uint rawSpiritbond)
        {
            var spiritbond = (ushort)Math.Min(rawSpiritbond, Equipment.FullSpiritbondRaw);

            // Slot emptied: clear cached values so lowest-condition recalculates
            if (ids[slot] != 0 && itemId == 0)
            {
                ids[slot] = 0;
                conditions[slot] = 0;
                spiritbonds[slot] = 0; // Reset spiritbond when slot cleared
                return true;
            }

            // Already-empty slot: skip, no change needed
            if (ids[slot] == 0 && itemId == 0)
                return false;

            var changed = conditions[slot] != condition || ids[slot] != itemId || spiritbonds[slot] != spiritbond;

            spiritbonds[slot] = spiritbond;
            conditions[slot] = condition;
            ids[slot] = itemId;
            return changed;
        }
    }
}
