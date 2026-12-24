using System;
using System.Numerics;

namespace RepairMe
{
    /// <summary>
    /// Factory for the <see cref="WindowItem"/>s a <see cref="DeclarativeWindow"/> draws. Value items and buttons are
    /// persisted unless <c>persist</c> is false: their edits are committed by the owning window once no item is active.
    /// </summary>
    internal static class UiItem
    {
        public static WindowTab Tab(string name, params WindowSection[] sections)
            => new(name, sections);

        public static WindowSection Section(string title, bool openByDefault, params WindowItem[] items)
            => new(title, openByDefault, items);

        public static SpacingItem Spacing()
            => new();

        public static BlankItem Blank()
            => new();

        public static TextItem Text(string text)
            => new(() => text);

        public static TextItem Text(Func<string> text)
            => new(text);

        public static ToggleItem Checkbox(string label, Func<bool> get, Action<bool> set, bool persist = true)
            => new(label, get, set, persist);

        public static TextInputItem TextInput(string label, Func<string> get, Action<string> set,
            int maxLength = Layout.DefaultTextInputLength, TextInputKind kind = TextInputKind.Text)
            => new(label, get, set, maxLength, kind);

        public static ComboItem Combo(string label, Func<int> get, string[] items, Action<int> set, bool persist = true)
            => new(label, get, () => items, set, persist);

        public static ComboItem Combo(string label, Func<int> get, Func<string[]> items, Action<int> set, bool persist = true)
            => new(label, get, items, set, persist);

        public static SliderIntItem SliderInt(string label, Func<int> get, Action<int> set, int min, int max)
            => new(label, get, set, min, max);

        public static DragFloatItem DragFloat(string label, Func<float> get, Action<float> set, DragRange? range = null)
            => new(label, get, set, range ?? new DragRange());

        public static DragFloat2Item DragFloat2(string label, Func<Vector2> get, Action<Vector2> set, DragRange? range = null)
            => new(label, get, set, range ?? new DragRange());

        public static ColorPickerItem Color(string label, Func<Vector4> get, Action<Vector4> set)
            => new(label, get, set);

        public static ButtonItem Button(string label, Action onClick, bool persist = true)
            => new(label, onClick, persist);

        public static IconButtonItem IconButton(string id, UiIcon icon, string tooltip, Action onClick, bool persist = true)
            => new(id, icon, tooltip, onClick, persist);

        public static ConditionalItem When(Func<bool> visible, WindowItem child)
            => new(visible, child);

        public static WidthItem Width(float chars, WindowItem child)
            => new(chars, child);

        public static FillWidthItem<T> Fill<T>(ValueItem<T> child)
            => new(child);

        public static SameLineItem SameLine(params WindowItem[] items)
            => new(items);

        public static GridItem Grid(string key, int columns, params WindowItem[] items)
            => new(key, columns, items);

        public static TableItem Table(string key, TableColumn[] columns, Func<TableRow[]> rows)
            => new(key, columns, rows);

        public static IconRowTableItem IconRowTable(string key, string heading, UiIcon icon, string tooltip,
            Func<IconRow[]> rows)
            => new(key, heading, icon, tooltip, rows);
    }
}
