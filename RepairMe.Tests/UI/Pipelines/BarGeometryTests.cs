using System.Numerics;
using Xunit;

namespace RepairMe.Tests;

public class BarGeometryTests
{
    private static readonly Vector2 TopLeft = new(10, 20);
    private static readonly Vector2 Size = new(100, 40);

    [Theory]
    [InlineData(BarOrientation.LeftToRight, 10, 20, 35, 60)]
    [InlineData(BarOrientation.RightToLeft, 85, 20, 110, 60)]
    [InlineData(BarOrientation.TopToBottom, 10, 20, 110, 30)]
    [InlineData(BarOrientation.BottomToTop, 10, 50, 110, 60)]
    public void Fill_covers_the_progress_fraction_from_the_starting_edge(BarOrientation orientation,
        float minX, float minY, float maxX, float maxY)
        => Assert.Equal((new Vector2(minX, minY), new Vector2(maxX, maxY)), BarGeometry.Fill(orientation, TopLeft, Size, 0.25f));

    [Theory]
    [InlineData(BarOrientation.LeftToRight, 35, 20, 37, 60)]
    [InlineData(BarOrientation.RightToLeft, 85, 20, 87, 60)]
    [InlineData(BarOrientation.TopToBottom, 10, 30, 110, 32)]
    [InlineData(BarOrientation.BottomToTop, 10, 50, 110, 52)]
    public void Marker_sits_at_its_fraction_and_extends_right_or_down(BarOrientation orientation,
        float minX, float minY, float maxX, float maxY)
        => Assert.Equal((new Vector2(minX, minY), new Vector2(maxX, maxY)), BarGeometry.Marker(orientation, TopLeft, Size, 0.25f, 2f));

    [Fact]
    public void Unknown_orientations_fill_the_whole_bar()
        => Assert.Equal((TopLeft, TopLeft + Size), BarGeometry.Fill((BarOrientation)7, TopLeft, Size, 0.25f));
}
