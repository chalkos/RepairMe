using System.Numerics;

namespace RepairMe
{
    internal enum AlertKind
    {
        Normal,
        Critical,
        Alert,
        Repairable,
    }

    /// <summary>An alert's state for one frame; <see cref="Changed"/> is set on the frame it becomes active or clears.</summary>
    internal readonly record struct AlertState(
        bool IsActive,
        AlertKind Kind,
        string Text,
        Vector4 Color,
        Vector4 Background,
        bool Changed)
    {
        public static AlertState Inactive(bool changed = false)
            => new(false, AlertKind.Normal, string.Empty, Vector4.Zero, Vector4.Zero, changed);

        /// <summary>
        /// An enabled alert shows while active, and also while the UI is unlocked so it can be dragged into place.
        /// </summary>
        public bool IsVisible(bool enabled, bool unlocked) => enabled && (IsActive || unlocked);
    }
}
