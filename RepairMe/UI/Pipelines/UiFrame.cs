using Dalamud.Bindings.ImGui;

namespace RepairMe
{
    /// <summary>Per-frame UI state that callers read without touching ImGui.</summary>
    internal static class UiFrame
    {
        internal static (int Width, int Height) ViewportSize
        {
            get
            {
                // Casting to int truncates toward zero, same as floor+cast for positive values.
                var size = ImGui.GetMainViewport().Size;
                return ((int)size.X, (int)size.Y);
            }
        }

        internal static int Number => ImGui.GetFrameCount();
    }
}
