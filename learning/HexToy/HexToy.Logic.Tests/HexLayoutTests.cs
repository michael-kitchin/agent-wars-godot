namespace HexToy.Logic.Tests;

/// <summary>Checks the placement, picking and validation contract of <see cref="HexLayout"/>.</summary>
/// <remarks>
/// <para>Purpose: Settles the geometry before anything draws it.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class HexLayoutTests
{
    /// <summary>Checks that picking a hex's own center returns that hex.</summary>
    /// <remarks>
    /// <para>Purpose: Proves placement and picking invert each other over a whole board.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Every hex of a radius-3 board maps back to itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexAtCenterReturnsTheSameHex()
    {
        var layout = new HexLayout(1.0);
        var board = HexBoard.CreateHexagon(3);

        Assert.All(board.Hexes, hex => Assert.Equal(hex, layout.HexAt(layout.CenterOf(hex))));
    }

    /// <summary>Checks that points near each corner still belong to the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Catches rounding done on Q and R alone, which fails near corners.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: A point 90 percent of the way to each corner maps to the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PointsNearCornersStayInTheirHex()
    {
        var layout = new HexLayout(2.5);
        var board = HexBoard.CreateHexagon(3);

        foreach (HexCoordinate hex in board.Hexes)
        {
            PlanePoint center = layout.CenterOf(hex);
            foreach (PlanePoint corner in layout.CornersOf(hex))
            {
                var near = new PlanePoint(
                    center.X + (0.9 * (corner.X - center.X)),
                    center.Z + (0.9 * (corner.Z - center.Z)));

                Assert.Equal(hex, layout.HexAt(near));
            }
        }
    }

    /// <summary>Checks that a hex has six corners all one size away from its center.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the outline matches the layout's size.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Six corners, each at the size from the center.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CornersLieOneSizeFromTheCenter()
    {
        var layout = new HexLayout(2.0);
        var hex = new HexCoordinate(1, -2);
        PlanePoint center = layout.CenterOf(hex);

        IReadOnlyList<PlanePoint> corners = layout.CornersOf(hex);

        Assert.Equal(6, corners.Count);
        Assert.All(corners, corner => Assert.Equal(2.0, Math.Sqrt(Math.Pow(corner.X - center.X, 2) + Math.Pow(corner.Z - center.Z, 2)), 9));
    }

    /// <summary>Checks that an unusable size is rejected.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the constructor guards its one input.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Zero, negative and non-finite sizes throw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidSizeThrows(double size) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new HexLayout(size));
}
