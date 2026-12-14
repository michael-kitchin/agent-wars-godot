using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the geometry of the sight lines.</summary>
/// <remarks>
/// <para>Purpose: Checks the inset of the ends, the short lines, the share and the opacity along a line, the rings, and a line across the 180 degree meridian, on a small wrapping map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightMeshTests
{
    /// <summary>The coin radius that the ends are inset by.</summary>
    private const double Radius = TokenPlacement.Radius;

    /// <summary>A wrapping frame 64 world units wide.</summary>
    private static readonly SurfaceFrame Frame = new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / 64.0,
        Columns = 64,
        Rows = 48,
        UnitsPerPlane = 64.0 / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = true,
    };

    /// <summary>Flat ground on that frame.</summary>
    private static readonly DrawnGround Ground = new(GroundFactory.Surface(Frame, (_, _) => 0), 1.0);

    /// <summary>The seat of every test line.</summary>
    private static readonly SeatId Seat = new(1);

    /// <summary>Takes the cell at a place on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The tests name places by latitude and longitude.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A cell of resolution 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude.</param>
    /// <param name="longitude">The longitude.</param>
    private static HexCell Cell(double latitude, double longitude) => HexGrid.CellAt(new LatLng(latitude, longitude), 3);

    /// <summary>Builds the geometry of lines.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The geometry with the widths of an order line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beams">The beams.</param>
    private static SightGeometry Build(params SightBeam[] beams) => SightMesh.Build(SightLines.Of([.. beams]), Ground, 0.45, 0.8, Radius);

    /// <summary>The point that a part's first two vertices enclose.</summary>
    /// <remarks>
    /// <para>Purpose: The middle of the ribbon's end, in the column's coordinates.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: x and z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    /// <param name="vertex">The index of the first of the two vertices of the end.</param>
    private static (double X, double Z) Middle(SightPart part, int vertex) =>
        ((part.Positions[vertex * 3] + part.Positions[(vertex + 1) * 3]) / 2.0, (part.Positions[(vertex * 3) + 2] + part.Positions[((vertex + 1) * 3) + 2]) / 2.0);

    /// <summary>A long line starts and ends one coin radius from the hex centers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's inset.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first and last points are a coin radius from the centers, the share runs from 0 to 1, and the casing has its own part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongLineIsInsetByACoinRadiusAtBothEnds()
    {
        HexCell from = Cell(10, 0);
        HexCell to = Cell(10, 30);
        SightGeometry geometry = Build(new SightBeam(Seat, from, to, true));
        SightPart color = Assert.Single(geometry.Parts, part => !part.IsCasing);
        Assert.Single(geometry.Parts, part => part.IsCasing);
        WorldPoint start = Frame.WorldAt(HexGrid.Center(from));
        WorldPoint end = Frame.WorldAt(HexGrid.Center(to));
        (double x, double z) = Middle(color, 0);
        Assert.Equal(Radius, Math.Sqrt(Math.Pow(x - start.X, 2) + Math.Pow(z - start.Z, 2)), 1);
        int last = (color.Positions.Length / 3) - 2;
        (double lastX, double lastZ) = Middle(color, last);
        Assert.Equal(Radius, Math.Sqrt(Math.Pow(lastX - end.X, 2) + Math.Pow(lastZ - end.Z, 2)), 1);
        Assert.Equal(0f, color.Uvs[0]);
        Assert.Equal(1f, color.Uvs[(last * 2)], 4);
    }

    /// <summary>A line shorter than two insets is cut by a quarter of its length, and one without length is left out.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two special cases.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The short line keeps half of its length, and a line from a hex to itself has no part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortLineIsCutByAQuarterAndAnEmptyOneIsLeftOut()
    {
        HexCell from = Cell(10, 0);
        HexCell to = Cell(10, 3);
        double length = Math.Abs(Frame.WorldAt(HexGrid.Center(to)).X - Frame.WorldAt(HexGrid.Center(from)).X);
        Assert.True(length < 2.0 * Radius);
        SightPart color = Assert.Single(Build(new SightBeam(Seat, from, to, false)).Parts, part => !part.IsCasing);
        (double firstX, _) = Middle(color, 0);
        (double lastX, _) = Middle(color, (color.Positions.Length / 3) - 2);
        Assert.Equal(length / 2.0, Math.Abs(lastX - firstX), 1);
        Assert.Empty(Build(new SightBeam(Seat, from, from, true)).Parts);
    }

    /// <summary>The opacity falls along the line, and the casing has a fraction of it.</summary>
    /// <remarks>
    /// <para>Purpose: The style numbers of an ongoing line and of a new contact.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first vertex of the core has the start opacity and the last the end opacity, both lifted for the lit map. The casing is white with 0.8 of the reference's opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOpacityFallsAlongTheLine()
    {
        SightGeometry geometry = Build(new SightBeam(Seat, Cell(10, 0), Cell(10, 30), true));
        SightPart color = geometry.Parts.Single(part => !part.IsCasing);
        SightPart casing = geometry.Parts.Single(part => part.IsCasing);
        int last = (color.Colors.Length / 4) - 1;
        Assert.Equal(SightLines.LitCoreOpacity(SightLines.NewContact.StartOpacity), color.Colors[3], 3);
        Assert.Equal(SightLines.LitCoreOpacity(SightLines.NewContact.EndOpacity), color.Colors[(last * 4) + 3], 3);
        Assert.Equal(SightLines.CasingAlpha * SightLines.NewContact.StartOpacity, casing.Colors[3], 3);
        Assert.Equal([1f, 1f, 1f], casing.Colors.Take(3));
    }

    /// <summary>A ring is made for each seat and hex among the new contacts only.</summary>
    /// <remarks>
    /// <para>Purpose: Two lines into one hex make one ring, and an ongoing line makes none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two rings for three new contacts and one ongoing line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RingsComeFromNewContactsOnePerSeatAndHex()
    {
        HexCell target = Cell(10, 30);
        SightGeometry geometry = Build(
            new SightBeam(Seat, Cell(10, 0), target, true),
            new SightBeam(Seat, Cell(20, 0), target, true),
            new SightBeam(new SeatId(2), Cell(10, 0), target, true),
            new SightBeam(Seat, Cell(10, 0), Cell(30, 30), false));
        Assert.Equal(2, geometry.Rings.Length);
        Assert.All(geometry.Rings, ring => Assert.InRange(ring.Column, 0, TerrainColumns.Count - 1));
    }

    /// <summary>A line across the 180 degree meridian is as short as the way across it.</summary>
    /// <remarks>
    /// <para>Purpose: The route wraps, and each part lies in its own column in that column's coordinates.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The shares of the color parts cover 0 to 1 once, every number is finite, and the ribbons together are about as long as the short way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALineAcrossTheMeridianTakesTheShortWay()
    {
        HexCell from = Cell(10, 175);
        HexCell to = Cell(10, -175);
        SightPart[] parts = [.. Build(new SightBeam(Seat, from, to, true)).Parts.Where(part => !part.IsCasing)];
        Assert.NotEmpty(parts);
        Assert.All(parts, part => Assert.All(part.Positions, number => Assert.True(float.IsFinite(number))));
        double reach = parts.Sum(part => part.Positions.Where((_, index) => index % 3 == 0).Max() - part.Positions.Where((_, index) => index % 3 == 0).Min());
        Assert.True(reach < 8.0, $"The ribbons span {reach}");
        Assert.Equal(0f, parts.Min(part => part.Uvs.Where((_, index) => index % 2 == 0).Min()));
        Assert.Equal(1f, parts.Max(part => part.Uvs.Where((_, index) => index % 2 == 0).Max()), 4);
    }

    /// <summary>No lines give no parts.</summary>
    /// <remarks>
    /// <para>Purpose: A turn without sight lines costs nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Empty geometry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoLinesGiveNothing()
    {
        SightGeometry geometry = SightMesh.Build(SightLines.Of(ImmutableArray<SightBeam>.Empty), Ground, 0.45, 0.8, Radius);
        Assert.Empty(geometry.Parts);
        Assert.Empty(geometry.Rings);
    }
}
