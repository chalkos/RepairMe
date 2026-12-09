using System;
using System.Linq;
using System.Numerics;
using System.Text;

namespace RepairMe
{
    /// <summary>Direction a progress bar fills in. Stored in the configuration by value.</summary>
    public enum BarOrientation
    {
        LeftToRight = 0,
        RightToLeft = 1,
        TopToBottom = 2,
        BottomToTop = 3,
    }

    internal static class BarOrientations
    {
        /// <summary>Display names, indexed by <see cref="BarOrientation"/> value: "LeftToRight" reads "Left to right".</summary>
        internal static string[] Labels { get; } = Enum.GetValues<BarOrientation>().Select(Label).ToArray();

        private static string Label(BarOrientation orientation)
        {
            var name = orientation.ToString();
            var label = new StringBuilder(name[..1]);
            foreach (var c in name[1..])
                label.Append(char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c);
            return label.ToString();
        }
    }

    internal static class BarGeometry
    {
        /// <summary>Rect covered by the filled part of a bar at <paramref name="progress"/> (0-1).</summary>
        internal static (Vector2 Min, Vector2 Max) Fill(BarOrientation orientation, Vector2 topLeft, Vector2 size, float progress)
        {
            var bottomRight = topLeft + size;
            return orientation switch
            {
                BarOrientation.LeftToRight => (topLeft, new Vector2(topLeft.X + size.X * progress, bottomRight.Y)),
                BarOrientation.RightToLeft => (new Vector2(topLeft.X + size.X * (1 - progress), topLeft.Y), bottomRight),
                BarOrientation.TopToBottom => (topLeft, new Vector2(bottomRight.X, topLeft.Y + size.Y * progress)),
                BarOrientation.BottomToTop => (new Vector2(topLeft.X, topLeft.Y + size.Y * (1 - progress)), bottomRight),
                _ => (topLeft, bottomRight),
            };
        }

        /// <summary>
        /// Rect of a marker <paramref name="thickness"/> wide at fraction <paramref name="at"/> along the fill direction,
        /// extending right or down from that point.
        /// </summary>
        internal static (Vector2 Min, Vector2 Max) Marker(BarOrientation orientation, Vector2 topLeft, Vector2 size, float at, float thickness)
        {
            var bottomRight = topLeft + size;
            return orientation switch
            {
                BarOrientation.LeftToRight or BarOrientation.RightToLeft => MarkerX(orientation == BarOrientation.LeftToRight ? at : 1 - at),
                BarOrientation.TopToBottom or BarOrientation.BottomToTop => MarkerY(orientation == BarOrientation.TopToBottom ? at : 1 - at),
                _ => (topLeft, bottomRight),
            };

            (Vector2, Vector2) MarkerX(float fraction)
            {
                var x = topLeft.X + size.X * fraction;
                return (new Vector2(x, topLeft.Y), new Vector2(x + thickness, bottomRight.Y));
            }

            (Vector2, Vector2) MarkerY(float fraction)
            {
                var y = topLeft.Y + size.Y * fraction;
                return (new Vector2(topLeft.X, y), new Vector2(bottomRight.X, y + thickness));
            }
        }
    }
}
