using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using UiConstants = RepairMe.RepairMeConstants.Ui;

namespace RepairMe
{
    /// <summary>Selects one overlay's position inside a position profile.</summary>
    internal delegate ref Vector2 PositionSelector(PositionProfile profile);

    /// <summary>Drag state shared by every overlay, so only one is dragged at a time.</summary>
    internal sealed class OverlayDragState
    {
        public bool IsDragging { get; set; }
    }

    internal interface IOverlayHost
    {
        bool UnlockedUiMode { get; }
        bool IsDrawingFirstFrame { get; }
        PositionProfile Positions { get; }
        OverlayDragState Drag { get; }
        AlertFontState Fonts { get; }
        void SaveConfiguration();
    }

    internal readonly record struct BarStyle(Vector2 Size, BarOrientation Orientation, float Rounding, float BorderSize, Vector4 BorderColor);

    /// <summary>Progress and markers are 0-1 fractions of the bar.</summary>
    internal readonly record struct BarState(float Progress, Vector4 FgColor, Vector4 BgColor, float[] Points, Vector4 PointsColor);

    /// <summary>A scale selects a scaled font; a click action makes the overlay clickable while the UI is locked.</summary>
    internal readonly record struct TextOverlayContent(string Text, Vector4 Color, Vector4 Background, float? Scale = null, Action? Click = null);

    /// <summary>
    /// An always-open, undecorated Dalamud window at a profile position. While the UI is unlocked it shows an
    /// editing frame and can be dragged; otherwise it ignores input and draws no background.
    /// </summary>
    internal abstract class OverlayItem : Window
    {
        private const ImGuiWindowFlags BaseFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse |
                                                   ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.AlwaysAutoResize |
                                                   ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoDocking;

        protected static readonly Vector4 EditingBorderColor = new(1f, 0f, 0f, 1f);
        private static readonly Vector4 EditingBackground = new(1f, 0f, 0f, 0.3f);

        protected readonly IOverlayHost Host;
        private readonly Func<bool> _shouldRender;
        private readonly PositionSelector _position;
        private readonly bool _useMinimumWindowSize;
        private ImRaii.StyleDisposable? _style;
        private ImRaii.ColorDisposable? _colors;
        private bool _failed;

        protected OverlayItem(IOverlayHost host, string windowName, Func<bool> shouldRender, PositionSelector position,
            bool useMinimumWindowSize)
            : base(windowName, BaseFlags, forceMainWindow: true)
        {
            Host = host;
            _shouldRender = shouldRender;
            _position = position;
            _useMinimumWindowSize = useMinimumWindowSize;

            IsOpen = true;
            PositionCondition = ImGuiCond.Always;
            RespectCloseHotkey = false;
            InhibitAtkCollision = false;
            DisableWindowSounds = true;
            DisableFadeInFadeOut = true;
            ShowCloseButton = false;
            AllowPinning = false;
            AllowClickthrough = false;
            AllowBackgroundBlur = false;
        }

        protected abstract Vector2? ContentSize { get; }

        protected abstract void DrawContent(ref Vector2 position);

        public override void PreOpenCheck() => IsOpen = true;

        public override bool DrawConditions() => _shouldRender();

        public override void PreDraw()
        {
            Flags = Host.UnlockedUiMode ? BaseFlags : BaseFlags | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoBackground;
            Position = Host.Drag.IsDragging ? null : _position(Host.Positions);
            Size = ContentSize is { } size ? (size + ImGui.GetStyle().WindowPadding * 2) / ImGuiHelpers.GlobalScale : null;

            _style = ImRaii.PushStyle(ImGuiStyleVar.WindowMinSize, new Vector2(0, ImGui.GetFontSize()), _useMinimumWindowSize)
                .Push(ImGuiStyleVar.WindowBorderSize, 3f);
            _colors = ImRaii.PushColor(ImGuiCol.Border, EditingBorderColor)
                .Push(ImGuiCol.WindowBg, EditingBackground);
        }

        public override void PostDraw()
        {
            _colors?.Dispose();
            _style?.Dispose();
            _colors = null;
            _style = null;
        }

        // Errors are contained here: an exception escaping Draw makes Dalamud replace the overlay with its error window.
        public sealed override void Draw()
        {
            try
            {
                DrawContent(ref _position(Host.Positions));
                _failed = false;
            }
            catch (Exception ex)
            {
                if (!_failed)
                    RepairMe.Log.Error(ex, $"[RepairMe] Failed to draw overlay {WindowName}");
                _failed = true;
            }
        }

        // https://github.com/UnknownX7/QoLBar/blob/f73515daf812058d0af58cdbd0942249474e9cf8/UI/BarUI.cs
        protected void CheckDrag(ref Vector2 position)
        {
            if (!Host.UnlockedUiMode || Host.IsDrawingFirstFrame)
                return;

            var drag = Host.Drag;
            var dragging = !drag.IsDragging
                ? ImGui.IsWindowFocused() && ImGui.IsWindowHovered() && !ImGui.IsMouseClicked(ImGuiMouseButton.Left) &&
                  ImGui.IsMouseDragging(ImGuiMouseButton.Left, 5)
                : !ImGui.IsMouseReleased(ImGuiMouseButton.Left);

            if (dragging)
                drag.IsDragging = true;

            if (drag.IsDragging && ImGui.IsWindowFocused())
            {
                position += ImGui.GetMouseDragDelta(ImGuiMouseButton.Left, 0);
                ImGui.ResetMouseDragDelta();
            }

            if (!dragging && drag.IsDragging)
            {
                drag.IsDragging = false;
                Host.SaveConfiguration();
            }
        }
    }

    internal sealed class BarOverlayItem : OverlayItem
    {
        private readonly Func<BarStyle> _style;
        private readonly Func<BarState> _state;

        public BarOverlayItem(IOverlayHost host, string windowName, Func<bool> shouldRender, PositionSelector position,
            Func<BarStyle> style, Func<BarState> state)
            : base(host, windowName, shouldRender, position, useMinimumWindowSize: false)
        {
            _style = style;
            _state = state;
        }

        protected override Vector2? ContentSize => _style().Size;

        protected override void DrawContent(ref Vector2 position)
        {
            CheckDrag(ref position);

            var style = _style();
            if (Host.UnlockedUiMode)
                style = style with { BorderColor = EditingBorderColor };

            DrawBar(_state(), style);
        }

        private static void DrawBar(BarState state, BarStyle style)
        {
            var innerOffset = style.BorderSize;
            var outerOffset = MathF.Ceiling(style.BorderSize / 2f) - 0.5f;
            var screenPos = ImGui.GetCursorScreenPos();
            var outerTopLeft = screenPos + Vector2.One * outerOffset;
            var outerSize = style.Size - Vector2.One * outerOffset * 2;
            var topLeft = screenPos + Vector2.One * innerOffset;
            var size = style.Size - Vector2.One * innerOffset * 2;
            var bottomRight = topLeft + size;

            var bdl = ImGui.GetBackgroundDrawList(ImGui.GetMainViewport());

            if (style.BorderSize > 0)
                bdl.AddRect(outerTopLeft, outerTopLeft + outerSize,
                    ImGui.GetColorU32(style.BorderColor), style.Rounding, ImDrawFlags.Closed, style.BorderSize);

            bdl.AddRectFilled(topLeft, bottomRight, ImGui.GetColorU32(state.BgColor), style.Rounding);

            var (fillMin, fillMax) = BarGeometry.Fill(style.Orientation, topLeft, size, state.Progress);
            FillClipped(fillMin, fillMax, state.FgColor);

            var thickness = UiConstants.BarPointSize * ImGuiHelpers.GlobalScale;
            foreach (var point in state.Points)
            {
                if (state.Progress < point || point < 0)
                    continue;

                var (markerMin, markerMax) = BarGeometry.Marker(style.Orientation, topLeft, size, point, thickness);
                FillClipped(markerMin, markerMax, state.PointsColor);
            }

            // The full rounded rect is drawn under a clip so partial fills keep the bar's rounded corners.
            void FillClipped(Vector2 clipMin, Vector2 clipMax, Vector4 color)
            {
                bdl.PushClipRect(clipMin, clipMax);
                bdl.AddRectFilled(topLeft, bottomRight, ImGui.GetColorU32(color), style.Rounding);
                bdl.PopClipRect();
            }
        }
    }

    internal sealed class TextOverlayItem : OverlayItem
    {
        private readonly Func<TextOverlayContent> _content;

        public TextOverlayItem(IOverlayHost host, string windowName, Func<bool> shouldRender, PositionSelector position,
            Func<TextOverlayContent> content, bool useMinimumWindowSize = false)
            : base(host, windowName, shouldRender, position, useMinimumWindowSize)
        {
            _content = content;
        }

        protected override Vector2? ContentSize => null;

        protected override void DrawContent(ref Vector2 position)
        {
            var content = _content();
            var fontHandle = content.Scale.HasValue ? Host.Fonts.GetOrAdd(content.Scale.Value) : null;

            var scaledTextSize = ImGui.CalcTextSize(content.Text) * (content.Scale ?? 1.0f);
            var padding = Vector2.One * 2;
            padding.X += UiConstants.ProgressLabelPadding * 2;
            var childSize = scaledTextSize + padding;

            var childFlags = Host.UnlockedUiMode || content.Click != null ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs;

            using var childStyle = ImRaii.PushStyle(ImGuiStyleVar.ChildRounding, 5f);
            using var childColor = ImRaii.PushColor(ImGuiCol.ChildBg, content.Background);
            using var child = ImRaii.Child("##child", childSize, false, childFlags);
            if (!child)
                return;

            CheckDrag(ref position);

            using (fontHandle?.Push())
            using (ImRaii.PushColor(ImGuiCol.Text, content.Color))
            {
                ImGui.SetCursorPos((childSize - scaledTextSize) * 0.5f);
                ImGui.TextUnformatted(content.Text);
            }

            if (!Host.UnlockedUiMode && content.Click != null && ImGui.IsWindowHovered() &&
                ImGui.IsMouseReleased(ImGuiMouseButton.Left))
                content.Click();
        }
    }
}
