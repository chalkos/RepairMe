using System;
using System.Collections.Generic;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace RepairMe
{
    /// <summary>Scaled copies of the default Dalamud font for overlay text, cached by scale.</summary>
    internal sealed class OverlayFonts
    {
        private readonly Dictionary<float, (IFontHandle Handle, long LastUsed)> _handles = new();
        private readonly object _lock = new();
        private readonly IUiBuilder _uiBuilder;
        private long _tick;

        public OverlayFonts(IUiBuilder uiBuilder) => _uiBuilder = uiBuilder;

        /// <summary>The default Dalamud font at <paramref name="scale"/> times its default size.</summary>
        public IFontHandle GetOrAdd(float scale)
        {
            lock (_lock)
            {
                // Snap to the scale drag step so each step shares one font atlas.
                var step = Settings.OverlayScaleStep;
                var roundedScale = MathF.Round(scale / step) * step;
                _tick++;
                if (_handles.TryGetValue(roundedScale, out var existing))
                {
                    _handles[roundedScale] = (existing.Handle, _tick);
                    return existing.Handle;
                }

                if (_handles.Count >= Overlay.MaxFontHandles)
                {
                    var oldest = default(KeyValuePair<float, (IFontHandle Handle, long LastUsed)>);
                    var found = false;
                    foreach (var entry in _handles)
                    {
                        if (found && entry.Value.LastUsed >= oldest.Value.LastUsed) continue;
                        oldest = entry;
                        found = true;
                    }

                    oldest.Value.Handle.Dispose();
                    _handles.Remove(oldest.Key);
                }

                var targetFontSize = UiBuilder.DefaultFontSizePx * roundedScale;
                var result = _uiBuilder.FontAtlas.NewDelegateFontHandle(e =>
                    e.OnPreBuild(tk => tk.AddDalamudDefaultFont(targetFontSize)));
                _handles[roundedScale] = (result, _tick);
                return result;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                foreach (var entry in _handles.Values)
                    entry.Handle.Dispose();
                _handles.Clear();
            }
        }
    }
}
