using System;

namespace RepairMe
{
    internal class EquipmentTracker : IDisposable
    {
        private readonly EquipmentScanner _equipmentScanner;
        private EquipmentData? _lastEquipmentData;
        internal EquipmentData? GetLastEquipmentData() => _lastEquipmentData;
        internal int EquipmentVersion { get; private set; }
        internal event Action? EquipmentChanged;

        public EquipmentTracker(EquipmentScanner equipmentScanner)
        {
            _equipmentScanner = equipmentScanner;

            _equipmentScanner.NotificationTarget += OnNotificationTarget;
        }

        public void Dispose()
        {
            _equipmentScanner.NotificationTarget -= OnNotificationTarget;
            EquipmentChanged = null;
        }

        private void OnNotificationTarget(EquipmentData data)
        {
            _lastEquipmentData = data;
            EquipmentVersion++;
            EquipmentChanged?.Invoke();
        }
    }
}
