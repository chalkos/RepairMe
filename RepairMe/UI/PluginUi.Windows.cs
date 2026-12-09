using System;

namespace RepairMe
{
    internal partial class PluginUi
    {
        private bool disposed;

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;

            TryDisposeUiResource(_settingsWindow.FlushPendingChanges, "save pending settings");
            TryDisposeUiResource(_windows.Clear, "remove windows");
            TryDisposeUiResource(_dtr.RemoveEntries, "remove DTR entries");
            TryDisposeUiResource(_alertFonts.Dispose, "dispose alert fonts");
        }

        private static void TryDisposeUiResource(Action cleanup, string operation)
        {
            try
            {
                cleanup();
            }
            catch (Exception ex)
            {
                RepairMe.Log.Warning(ex, $"[RepairMe] Failed to {operation} during UI disposal");
            }
        }
    }
}
