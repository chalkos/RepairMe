using System;
using System.Reflection;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.Dtr;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace RepairMe
{
    public sealed class RepairMe : IDalamudPlugin
    {
        // Static DI properties — required pattern for Dalamud's [PluginService] attribute.
        // The null-forgiving operator (!) is needed because Dalamud injects these at runtime,
        // but the compiler sees them as uninitialized since they start as null.
        [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
        [PluginService] internal static ICommandManager         Commands        { get; private set; } = null!;
        [PluginService] internal static IDataManager            GameData        { get; private set; } = null!;
        [PluginService] internal static IClientState            ClientState     { get; private set; } = null!;
        [PluginService] internal static IChatGui                Chat            { get; private set; } = null!;
        [PluginService] internal static IFramework              Framework       { get; private set; } = null!;
        [PluginService] internal static ICondition              Conditions      { get; private set; } = null!;
        [PluginService] internal static IKeyState               Keys            { get; private set; } = null!;
        [PluginService] internal static IPlayerState            PlayerState     { get; private set; } = null!;
        [PluginService] internal static IPluginLog              Log             { get; private set; } = null!;
        [PluginService] internal static IDtrBar                 DtrBar          { get; private set; } = null!;
        [PluginService] internal static IGameGui                GameGui         { get; private set; } = null!;
        private readonly EquipmentScanner _equipmentScanner;
        private readonly EquipmentTracker _tracker;

        private readonly PluginUi _ui;
        private bool _disposed;

        // Dalamud loads plugins on a single thread, so concurrent access to Instance is not a concern.
        internal static RepairMe? Instance { get; private set; }

        // When loaded by LivePluginLoader, the executing assembly will be wrong.
        // Supplying this property allows LivePluginLoader to supply the correct location, so that
        // you have full compatibility when loaded normally and through LPL.
        public string AssemblyLocation { get; set; } = Assembly.GetExecutingAssembly().Location;
        public string Name => Plugin.Name;

        public RepairMe()
        {
            Instance = this;
            Log.Info("Plugin loaded");
            _equipmentScanner = new EquipmentScanner();
            _tracker = new EquipmentTracker(_equipmentScanner);
            _ui = new PluginUi(_tracker, new PlayerStatus(Configuration.GetOrLoad()), PluginInterface);

            // EquipmentTracker detects fresh equipment data; PluginUi owns the derived view and DTR rendering.
            // Wire them here so RepairMe remains composition/lifecycle code.
            _tracker.EquipmentChanged += _ui.OnEquipmentChanged;

            Commands.AddHandler(Plugin.Command, new CommandInfo(_ui.OnCommand)
            {
                HelpMessage = $"{Plugin.Name} plugin configuration. Usage: {Plugin.Command} [condition|spiritbond|missing] [bar|percent|alert]"
            });

            PluginInterface.UiBuilder.Draw += _ui.Draw;
            PluginInterface.UiBuilder.OpenMainUi += _ui.ToggleSettingsVisibility;
            PluginInterface.UiBuilder.OpenConfigUi += _ui.ToggleSettingsVisibility;

            // DTR entries created lazily on first dirty event
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            var log = Log;

            try
            {
                TryCleanup(() =>
                {
                    try
                    {
                        Commands.RemoveHandler(Plugin.Command);
                    }
                    catch (InvalidOperationException)
                    {
                        // Command was already removed by Dalamud or another unload path.
                    }
                }, log, "remove command handler");

                TryCleanup(() =>
                {
                    PluginInterface.UiBuilder.Draw -= _ui.Draw;
                    PluginInterface.UiBuilder.OpenMainUi -= _ui.ToggleSettingsVisibility;
                    PluginInterface.UiBuilder.OpenConfigUi -= _ui.ToggleSettingsVisibility;
                }, log, "unsubscribe UI builder handlers");

                TryCleanup(() => _tracker.EquipmentChanged -= _ui.OnEquipmentChanged, log, "unsubscribe equipment change handler");
                TryCleanup(_ui.Dispose, log, "dispose plugin UI");
                TryCleanup(_tracker.Dispose, log, "dispose equipment tracker");
                TryCleanup(_equipmentScanner.Dispose, log, "dispose equipment scanner");
            }
            finally
            {
                PluginInterface = null!;
                Commands = null!;
                GameData = null!;
                ClientState = null!;
                Chat = null!;
                Framework = null!;
                Conditions = null!;
                Keys = null!;
                PlayerState = null!;
                Log = null!;
                DtrBar = null!;
                Instance = null;
            }
        }

        private static void TryCleanup(Action cleanup, IPluginLog log, string operation)
        {
            try
            {
                cleanup();
            }
            catch (Exception ex)
            {
                log.Warning(ex, $"Failed to {operation} during disposal");
            }
        }
    }
}
