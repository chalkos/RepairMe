using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RepairMe
{
    /// <summary>
    /// Collects edits made through window items and commits them once no item is active,
    /// so a drag, slider or text edit is committed once when the user lets go.
    /// </summary>
    internal sealed class ItemContext
    {
        private readonly Action? _commit;
        private bool _dirty;

        public ItemContext(Action? commit) => _commit = commit;

        public void MarkChanged() => _dirty = true;

        public void CommitWhenIdle()
        {
            if (!ImGui.IsAnyItemActive())
                Flush();
        }

        public void Flush()
        {
            if (!_dirty)
                return;

            _dirty = false;
            _commit?.Invoke();
        }
    }

    /// <summary>The plugin's Dalamud window system: draws registered windows and overlays in order.</summary>
    internal sealed class WindowRegistry
    {
        private readonly WindowSystem _system;

        public WindowRegistry(string name) => _system = new WindowSystem(name);

        public void Add(Window window) => _system.AddWindow(window);

        public void Draw() => _system.Draw();

        public void Clear() => _system.RemoveAllWindows();
    }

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

    /// <summary>
    /// A window drawn from header items followed by tabs of collapsible sections.
    /// A single tab is drawn without a tab bar.
    /// </summary>
    internal sealed class DeclarativeWindow : Window
    {
        private readonly WindowItem[] _headerItems;
        private readonly WindowTab[] _tabs;
        private readonly ItemContext _context;

        private readonly Vector2? _initialCharsByLines;

        public DeclarativeWindow(string name, WindowItem[] headerItems, WindowTab[] tabs,
            Action? commit = null, Vector2? initialCharsByLines = null)
            : base(name)
        {
            _headerItems = headerItems;
            _tabs = tabs;
            _context = new ItemContext(commit);
            _initialCharsByLines = initialCharsByLines;
            SizeCondition = ImGuiCond.FirstUseEver;
        }

        public override void PreDraw()
        {
            if (_initialCharsByLines is { } size)
                Size = new Vector2(FontSpace.Text(size.X), ImGui.GetTextLineHeightWithSpacing() * size.Y) / ImGuiHelpers.GlobalScale;
        }

        public override void Draw()
        {
            foreach (var item in _headerItems)
                item.Draw(_context);

            DrawTabs();
            _context.CommitWhenIdle();
        }

        public bool Visible => IsOpen;

        public void ToggleVisible() => Toggle();

        public override void OnClose() => _context.Flush();

        /// <summary>Commits edits still held back by an active item.</summary>
        public void FlushPendingChanges() => _context.Flush();

        private void DrawTabs()
        {
            if (_tabs.Length == 1)
            {
                _tabs[0].Draw(_context);
                return;
            }

            using var tabBar = ImRaii.TabBar("##tabs");
            if (!tabBar)
                return;

            foreach (var tab in _tabs)
            {
                using var tabItem = ImRaii.TabItem(tab.Name);
                if (tabItem)
                    tab.Draw(_context);
            }
        }
    }

    internal sealed class WindowTab
    {
        private readonly WindowSection[] _sections;

        public WindowTab(string name, WindowSection[] sections)
        {
            Name = name;
            _sections = sections;
        }

        public string Name { get; }

        public void Draw(ItemContext context)
        {
            foreach (var section in _sections)
                section.Draw(context);
        }
    }

    internal sealed class WindowSection
    {
        private readonly string _title;
        private readonly ImGuiTreeNodeFlags _flags;
        private readonly WindowItem[] _items;

        public WindowSection(string title, bool openByDefault, WindowItem[] items)
        {
            _title = title;
            _flags = openByDefault ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
            _items = items;
        }

        public void Draw(ItemContext context)
        {
            using var header = ImRaii.Header(_title, _flags);
            if (!header)
                return;

            foreach (var item in _items)
                item.Draw(context);
        }
    }
}
