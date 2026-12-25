using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace RepairMe
{
    internal abstract class WindowItem
    {
        public abstract void Draw(ItemContext context);
    }

    /// <summary>
    /// Reads the bound value each frame, lets the widget edit a copy, and writes it back when the widget reports a change.
    /// Persisted items mark the context changed so the window commits the edit.
    /// </summary>
    internal abstract class ValueItem<T> : WindowItem
    {
        private readonly Func<T> _get;
        private readonly Action<T> _set;
        private readonly bool _persist;

        protected ValueItem(string label, Func<T> get, Action<T> set, bool persist)
        {
            Label = label;
            _get = get;
            _set = set;
            _persist = persist;
        }

        public string Label { get; }

        public sealed override void Draw(ItemContext context)
        {
            var value = _get();
            if (!DrawWidget(ref value))
                return;

            _set(value);
            if (_persist)
                context.MarkChanged();
        }

        protected abstract bool DrawWidget(ref T value);
    }

    internal sealed class ConditionalItem(Func<bool> visible, WindowItem child) : WindowItem
    {
        public override void Draw(ItemContext context)
        {
            if (visible()) child.Draw(context);
        }
    }

    internal sealed class ToggleItem : ValueItem<bool>
    {
        private readonly string _visibleLabel;

        public ToggleItem(string label, Func<bool> get, Action<bool> set, bool persist)
            : base(label, get, set, persist)
        {
            var idStart = label.IndexOf("##", StringComparison.Ordinal);
            _visibleLabel = idStart < 0 ? label : label[..idStart];
        }

        protected override bool DrawWidget(ref bool value)
        {
            var changed = ImGuiComponents.ToggleButton(Label, ref value);
            ImGui.SameLine();
            ImGui.TextUnformatted(_visibleLabel);
            return changed;
        }
    }

    internal enum TextInputKind
    {
        Text,
        NoBlanks,
        Digits,
    }

    internal sealed class TextInputItem : ValueItem<string>
    {
        private readonly int _maxLength;
        private readonly ImGuiInputTextFlags _flags;

        public TextInputItem(string label, Func<string> get, Action<string> set, int maxLength, TextInputKind kind)
            : base(label, get, set, persist: true)
        {
            _maxLength = maxLength;
            _flags = kind switch
            {
                TextInputKind.NoBlanks => ImGuiInputTextFlags.CharsNoBlank,
                TextInputKind.Digits => ImGuiInputTextFlags.CharsDecimal,
                _ => ImGuiInputTextFlags.None,
            };
        }

        // ESC can set the value to null; clearing the text sets it to "" — allow empty, block null.
        protected override bool DrawWidget(ref string value)
            => ImGui.InputText(Label, ref value, _maxLength, _flags) && value != null;
    }

    /// <summary>Shows an empty preview while the bound index is outside the item list.</summary>
    internal sealed class ComboItem : ValueItem<int>
    {
        private readonly Func<string[]> _items;

        public ComboItem(string label, Func<int> get, Func<string[]> items, Action<int> set, bool persist)
            : base(label, get, set, persist)
        {
            _items = items;
        }

        protected override bool DrawWidget(ref int value)
        {
            var items = _items();
            var preview = value >= 0 && value < items.Length ? items[value] : string.Empty;
            using var combo = ImRaii.Combo(Label, preview);
            if (!combo)
                return false;

            var changed = false;
            for (var i = 0; i < items.Length; i++)
            {
                if (!ImGui.Selectable(items[i], i == value))
                    continue;

                value = i;
                changed = true;
            }

            return changed;
        }
    }

    internal sealed class SliderIntItem : ValueItem<int>
    {
        private readonly int _min;
        private readonly int _max;

        public SliderIntItem(string label, Func<int> get, Action<int> set, int min, int max)
            : base(label, get, set, persist: true)
        {
            _min = min;
            _max = max;
        }

        protected override bool DrawWidget(ref int value)
            => ImGui.SliderInt(Label, ref value, _min, _max, "%d", ImGuiSliderFlags.AlwaysClamp);
    }

    /// <summary>Drag widgets clamp to [min, max] when min &lt; max, and are unbounded otherwise.</summary>
    internal sealed class DragFloatItem : ValueItem<float>
    {
        private readonly DragRange _range;

        public DragFloatItem(string label, Func<float> get, Action<float> set, DragRange range)
            : base(label, get, set, persist: true)
        {
            _range = range;
        }

        protected override bool DrawWidget(ref float value)
        {
            using var width = ImRaii.ItemWidth(FontSpace.Input(Layout.DragChars));
            return ImGui.DragFloat(Label, ref value, _range.Speed, _range.Min, _range.Max, _range.Format, _range.Flags);
        }
    }

    internal sealed class DragFloat2Item : ValueItem<Vector2>
    {
        private readonly DragRange _range;

        public DragFloat2Item(string label, Func<Vector2> get, Action<Vector2> set, DragRange range)
            : base(label, get, set, persist: true)
        {
            _range = range;
        }

        protected override bool DrawWidget(ref Vector2 value)
        {
            using var width = ImRaii.ItemWidth(FontSpace.Input(Layout.DragChars));
            return ImGui.DragFloat2(Label, ref value, _range.Speed, _range.Min, _range.Max, _range.Format, _range.Flags);
        }
    }

    internal readonly record struct DragRange(float Speed = 1f, float Min = 0f, float Max = 0f, int Decimals = 0)
    {
        public ImGuiSliderFlags Flags => Min < Max ? ImGuiSliderFlags.AlwaysClamp : ImGuiSliderFlags.None;

        public string Format => $"%.{Decimals}f";
    }

    internal sealed class ColorPickerItem : ValueItem<Vector4>
    {
        public ColorPickerItem(string label, Func<Vector4> get, Action<Vector4> set)
            : base(label, get, set, persist: true)
        {
        }

        protected override bool DrawWidget(ref Vector4 value)
            => ImGui.ColorEdit4(Label, ref value, ImGuiColorEditFlags.NoInputs);
    }

    internal sealed class SpacingItem : WindowItem
    {
        public override void Draw(ItemContext context) => ImGui.Spacing();
    }

    /// <summary>Draws nothing; fills a grid cell.</summary>
    internal sealed class BlankItem : WindowItem
    {
        public override void Draw(ItemContext context)
        {
        }
    }

    /// <summary>Unformatted text, read each frame.</summary>
    internal sealed class TextItem : WindowItem
    {
        private readonly Func<string> _text;

        public TextItem(Func<string> text) => _text = text;

        public override void Draw(ItemContext context) => ImGui.TextUnformatted(_text());
    }

    /// <summary>Persisted buttons mark the context changed after their action runs.</summary>
    internal sealed class ButtonItem : WindowItem
    {
        private readonly string _label;
        private readonly Action _onClick;
        private readonly bool _persist;

        public ButtonItem(string label, Action onClick, bool persist)
        {
            _label = label;
            _onClick = onClick;
            _persist = persist;
        }

        public override void Draw(ItemContext context)
        {
            if (!ImGui.Button(_label))
                return;

            _onClick();
            if (_persist)
                context.MarkChanged();
        }
    }

    internal enum UiIcon
    {
        Bug,
        Remove,
    }

    internal sealed class IconButtonItem : WindowItem
    {
        private readonly string _id;
        private readonly UiIcon _icon;
        private readonly string _tooltip;
        private readonly Action _onClick;
        private readonly bool _persist;

        public IconButtonItem(string id, UiIcon icon, string tooltip, Action onClick, bool persist)
        {
            _id = id;
            _icon = icon;
            _tooltip = tooltip;
            _onClick = onClick;
            _persist = persist;
        }

        public override void Draw(ItemContext context)
        {
            if (!DrawIconButton(_id, _icon, _tooltip))
                return;

            _onClick();
            if (_persist)
                context.MarkChanged();
        }

        internal static bool DrawIconButton(string id, UiIcon icon, string tooltip)
        {
            var clicked = ImGuiComponents.IconButton(id, icon switch
            {
                UiIcon.Bug => FontAwesomeIcon.Bug,
                _ => FontAwesomeIcon.Times,
            });
            if (ImGui.IsItemHovered())
            {
                using var tooltipScope = ImRaii.Tooltip();
                ImGui.TextUnformatted(tooltip);
            }

            return clicked;
        }
    }

    /// <summary>Converts widths measured in characters of the current font to pixels, so layouts follow Dalamud's font size.</summary>
    internal static class FontSpace
    {
        public static float Text(float chars) => ImGui.CalcTextSize("0").X * chars;

        public static float Input(float chars) => Text(chars) + ImGui.GetStyle().FramePadding.X * 2;
    }

    /// <summary>Sizes the child to a number of characters.</summary>
    internal sealed class WidthItem : WindowItem
    {
        private readonly float _chars;
        private readonly WindowItem _child;

        public WidthItem(float chars, WindowItem child)
        {
            _chars = chars;
            _child = child;
        }

        public override void Draw(ItemContext context)
        {
            ImGui.SetNextItemWidth(FontSpace.Input(_chars));
            _child.Draw(context);
        }
    }

    /// <summary>Stretches the child across the row, leaving room for its label and never narrower than the minimum.</summary>
    internal sealed class FillWidthItem<T> : WindowItem
    {
        private readonly ValueItem<T> _child;

        public FillWidthItem(ValueItem<T> child) => _child = child;

        public override void Draw(ItemContext context)
        {
            var labelWidth = ImGui.CalcTextSize(_child.Label, true).X + ImGui.GetStyle().ItemInnerSpacing.X;
            ImGui.SetNextItemWidth(MathF.Max(FontSpace.Input(Layout.TextInputMinChars), ImGui.GetContentRegionAvail().X - labelWidth));
            _child.Draw(context);
        }
    }

    internal sealed class SameLineItem : WindowItem
    {
        private readonly WindowItem[] _items;

        public SameLineItem(WindowItem[] items) => _items = items;

        public override void Draw(ItemContext context)
        {
            for (var i = 0; i < _items.Length; i++)
            {
                if (i > 0)
                    ImGui.SameLine();
                _items[i].Draw(context);
            }
        }
    }

    /// <summary>Lays items out left to right in a table of fixed column count.</summary>
    internal sealed class GridItem : WindowItem
    {
        private readonly string _key;
        private readonly int _columns;
        private readonly WindowItem[] _items;

        public GridItem(string key, int columns, WindowItem[] items)
        {
            _key = key;
            _columns = columns;
            _items = items;
        }

        public override void Draw(ItemContext context)
        {
            using var table = ImRaii.Table(_key + "##grid", _columns);
            if (!table)
                return;

            foreach (var item in _items)
            {
                ImGui.TableNextColumn();
                item.Draw(context);
            }
        }
    }

    /// <summary>A column sized to its content, or stretched over the remaining width.</summary>
    internal readonly record struct TableColumn(string Header, bool Stretch = false);

    internal readonly record struct TableRow(string[] Cells);

    /// <summary>A headed text table; rows are fetched each frame and extra cells beyond the column count are ignored.</summary>
    internal sealed class TableItem : WindowItem
    {
        private readonly string _key;
        private readonly TableColumn[] _columns;
        private readonly Func<TableRow[]> _rows;

        public TableItem(string key, TableColumn[] columns, Func<TableRow[]> rows)
        {
            _key = key;
            _columns = columns;
            _rows = rows;
        }

        public override void Draw(ItemContext context)
        {
            if (_columns.Length == 0)
                return;

            using var table = ImRaii.Table(_key + "##table", _columns.Length, ImGuiTableFlags.BordersInnerH);
            if (!table)
                return;

            foreach (var column in _columns)
                ImGui.TableSetupColumn(column.Header,
                    column.Stretch ? ImGuiTableColumnFlags.WidthStretch : ImGuiTableColumnFlags.WidthFixed);

            ImGui.TableHeadersRow();

            foreach (var row in _rows())
            {
                ImGui.TableNextRow();
                var cellCount = Math.Min(_columns.Length, row.Cells.Length);
                for (var c = 0; c < cellCount; c++)
                {
                    ImGui.TableSetColumnIndex(c);
                    ImGui.TextUnformatted(row.Cells[c]);
                }
            }
        }
    }

    internal readonly record struct IconRow(string Id, string Label, Action OnClick);

    /// <summary>A headed two-column table of icon buttons and labels; draws nothing while there are no rows.</summary>
    internal sealed class IconRowTableItem : WindowItem
    {
        private readonly string _key;
        private readonly string _heading;
        private readonly UiIcon _icon;
        private readonly string _tooltip;
        private readonly Func<IconRow[]> _rows;

        public IconRowTableItem(string key, string heading, UiIcon icon, string tooltip, Func<IconRow[]> rows)
        {
            _key = key;
            _heading = heading;
            _icon = icon;
            _tooltip = tooltip;
            _rows = rows;
        }

        public override void Draw(ItemContext context)
        {
            var rows = _rows();
            if (rows.Length == 0)
                return;

            ImGui.Spacing();
            ImGui.TextUnformatted(_heading);
            using var table = ImRaii.Table(_key + "##iconrowtable", 2);
            if (!table)
                return;

            ImGui.TableSetupColumn(_key + "-icon", ImGuiTableColumnFlags.WidthFixed,
                FontSpace.Input(Layout.IconColumnChars));
            ImGui.TableSetupColumn("Label##" + _key + "-label");

            foreach (var row in rows)
            {
                ImGui.TableNextColumn();
                if (IconButtonItem.DrawIconButton($"{_key}-{row.Id}", _icon, _tooltip))
                {
                    row.OnClick();
                    context.MarkChanged();
                }

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(row.Label);
            }
        }
    }
}
