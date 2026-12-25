using System;
using System.Collections.Generic;
using System.Diagnostics;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel;

namespace RepairMe
{
    /// <summary>
    /// Owns the plugin's windows, overlays and DTR entries and drives them each frame. Partial files group the
    /// settings window, debug window, overlays, alerts, DTR bar and slash commands.
    /// </summary>
    internal partial class PluginUi : IDisposable
    {
        private static IPlayerState PlayerState => RepairMe.PlayerState;

        /// <summary>Loaded once in the constructor to avoid repeated GetOrLoad() lock contention.</summary>
        private readonly Configuration _config;
        private readonly DtrState _dtr;
        private readonly EquipmentTracker _tracker;
        private readonly PlayerStatus _playerStatus;
        private readonly WindowRegistry _windows = new(Plugin.Name);
        private readonly DeclarativeWindow _settingsWindow;
        private readonly DeclarativeWindow _debugWindow;
        private readonly Stopwatch _testingTimer = Stopwatch.StartNew();

        private PositionProfile _position = new();
        private EquipmentMetrics _metrics = EquipmentMetrics.Initial;
        private bool _moveUiEnabled;
        private bool _testingMode;
        private bool _isDrawingFirstFrame = true;
        private string _currentResolutionId = string.Empty;
        private bool _disposed;

        private ExcelSheet<Lumina.Excel.Sheets.Item>? _items;
        private ExcelSheet<Lumina.Excel.Sheets.ClassJob>? _classJobs;
        private ExcelSheet<Lumina.Excel.Sheets.Item> Items => _items ??= RepairMe.GameData.GetExcelSheet<Lumina.Excel.Sheets.Item>();
        private OffHandUnlockLevels? _offHandUnlockLevels;
        private OffHandUnlockLevels OffHandUnlocks => _offHandUnlockLevels ??= new OffHandUnlockLevels(Items);
        private ExcelSheet<Lumina.Excel.Sheets.ClassJob> ClassJobs => _classJobs ??= RepairMe.GameData.GetExcelSheet<Lumina.Excel.Sheets.ClassJob>();

        // Derived equipment view; recomputed only when the equipment or the item-level filter changes.
        private int _viewVersion = -1;
        private int _viewMinItemLevel = -1;
        private float _viewCondition = Equipment.FullPercent;
        private int _viewConditionSlot;
        private SpiritbondFilterResult _spiritbondView = SpiritbondFilterResult.Empty;

        internal PluginUi(EquipmentTracker tracker, PlayerStatus playerStatus, IDalamudPluginInterface pluginInterface)
        {
            _tracker = tracker;
            _playerStatus = playerStatus;
            _overlayFonts = new OverlayFonts(pluginInterface.UiBuilder);
            _config = Configuration.GetOrLoad();
            _dtr = new DtrState(_config,
                RepairMe.DtrBar.Get($"{Plugin.Name} Condition", "Condition: --%"),
                RepairMe.DtrBar.Get($"{Plugin.Name} Spiritbond", "Spiritbond: --%"));

            foreach (var overlay in CreateOverlays())
                _windows.Add(overlay);

            _settingsWindow = CreateSettingsWindow();
            _debugWindow = CreateDebugWindow();
            _windows.Add(_settingsWindow);
            _windows.Add(_debugWindow);
        }

        private bool IsUiUnlocked => _moveUiEnabled && _settingsWindow.Visible;

        private bool TestingActive => _settingsWindow.Visible && _testingMode;

        internal void OnEquipmentChanged()
        {
            RefreshEquipmentView();
            if (!TestingActive)
                UpdateLiveDtr();
        }

        public void Draw()
        {
            try
            {
                if (!_playerStatus.IsActive) return;

                var resolutionId = SelectPositionProfile();
                UpdateMetrics();

                if (_currentResolutionId != resolutionId)
                {
                    _currentResolutionId = resolutionId;
                    _isDrawingFirstFrame = true;
                }

                UpdateAlerts();
                _windows.Draw();

                _isDrawingFirstFrame = false;
            }
            catch (Exception ex)
            {
                RepairMe.Log.Error(ex, "Prevented a UI crash");
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            TryDisposeUiResource(_settingsWindow.FlushPendingChanges, "save pending settings");
            TryDisposeUiResource(_windows.Clear, "remove windows");
            TryDisposeUiResource(_dtr.RemoveEntries, "remove DTR entries");
            TryDisposeUiResource(_overlayFonts.Dispose, "dispose overlay fonts");
        }

        private static void TryDisposeUiResource(Action cleanup, string operation)
        {
            try
            {
                cleanup();
            }
            catch (Exception ex)
            {
                RepairMe.Log.Warning(ex, $"Failed to {operation} during UI disposal");
            }
        }

        private void RefreshEquipmentView()
        {
            var version = _tracker.EquipmentVersion;
            var minLevel = _config.MinSpiritbondItemLevel;
            if (version == _viewVersion && minLevel == _viewMinItemLevel)
                return;

            _viewVersion = version;
            _viewMinItemLevel = minLevel;

            var e = _tracker.GetLastEquipmentData();
            _viewCondition = e?.LowestConditionPercent ?? Equipment.FullPercent;
            _viewConditionSlot = e?.LowestConditionSlot ?? 0;
            _spiritbondView = EquipmentAnalysis.FilterSpiritbondByItemLevel(e, minLevel, Items);
        }

        private string SelectPositionProfile()
        {
            var (width, height) = UiFrame.ViewportSize;
            var resolutionId = $"{width}x{height}";

            if (_config.PositionProfiles.GetValueOrDefault(resolutionId) is not { } profile)
            {
                profile = new PositionProfile { ResolutionWidth = width, ResolutionHeight = height };
                if (_config.PositionProfiles.TryAdd(resolutionId, profile))
                {
                    _resolutionOptions.Invalidate();
                    _config.Save();
                }
            }

            _position = profile;
            return resolutionId;
        }

        // Testing mode replaces live values while the settings window is open; moving the UI pauses its cycle.
        private void UpdateMetrics()
        {
            if (!TestingActive)
            {
                RefreshEquipmentView();
                _metrics = new EquipmentMetrics(_viewCondition, _spiritbondView.Highest ?? 0f, _spiritbondView.Lowest ?? 0f,
                    _spiritbondView.Points);
                UpdateLiveDtr();
            }
            else
            {
                if (!IsUiUnlocked)
                    _metrics = TestingModeMetrics.At(_testingTimer.Elapsed.TotalSeconds);
                UpdateDtrBar(_metrics.Condition, 0, _metrics.Spiritbond, 0, _config.ShowDtrConditionLabel, _config.ShowDtrSpiritbondLabel);
            }
        }
    }
}
