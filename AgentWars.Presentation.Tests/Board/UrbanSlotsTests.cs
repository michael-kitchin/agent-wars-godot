using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the rule that places a block in its cell, on small hand-made cases.</summary>
/// <remarks>
/// <para>Purpose: No two blocks' squares may overlap, a cell that cannot move takes its middle, and the choice repeats.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanSlotsTests
{
    /// <summary>Real tactical cells near each other, so that each is within two steps of the first.</summary>
    private static readonly HexCell[] Cells = [.. HexGrid.Disk(HexGrid.CellAt(new LatLng(48.0, 2.0), 5), 1)];

    /// <summary>Makes a site at a made-up place.</summary>
    /// <param name="index">Which of the cells.</param>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    /// <param name="width">The block's side.</param>
    /// <param name="inradius">The inradius.</param>
    private static SlotSite Site(int index, double x, double z, double width = 0.3, double inradius = 1.0) =>
        new(Cells[index], Cells[0], new WorldPoint(x, z)) { Width = width, FallbackWidth = width, Inradius = inradius, Border = false, CityTurn = 0.0 };

    /// <summary>Squares side by side, corner to corner and across the 180th meridian.</summary>
    [Fact]
    public void SquaresOverlapOnlyWhenNoAxisSeparatesThem()
    {
        static SlotSquare At(double x, double yaw = 0.0) => new(new WorldPoint(x, 0.0), yaw, 1.0);
        double quarter = Math.PI / 4.0;
        double diagonal = Math.Sqrt(2.0);

        Assert.False(UrbanSlots.Overlap(At(0.0), At(1.01), 0.0, 0.0));
        Assert.True(UrbanSlots.Overlap(At(0.0), At(0.99), 0.0, 0.0));
        Assert.True(UrbanSlots.Overlap(At(0.0), At(1.01), 0.02, 0.0));
        Assert.False(UrbanSlots.Overlap(At(0.0, quarter), At(diagonal, quarter), 0.0, 0.0));
        Assert.True(UrbanSlots.Overlap(At(0.0, quarter), At(diagonal - 0.01, quarter), 0.0, 0.0));
        Assert.True(UrbanSlots.Overlap(At(-49.7), At(49.7), 0.0, 100.0));
        Assert.False(UrbanSlots.Overlap(At(-49.7), At(49.7), 0.0, 0.0));
    }

    /// <summary>A cell with room takes a slot off its middle when the middle is not allowed.</summary>
    [Fact]
    public void ALoneCellTakesAnOffsetSlot()
    {
        SlotSite site = Site(0, 0.0, 0.0);

        ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose([site], (_, square) => square.Center != site.Center, 0.0);

        Assert.NotEqual(site.Center, chosen[site.Cell].Center);
    }

    /// <summary>Cells closer than a block's full width get narrowed squares that do not overlap.</summary>
    [Fact]
    public void CloseCellsGetNarrowedSquaresThatDoNotOverlap()
    {
        double width = UrbanSlots.Width(0.34, 0.3);
        SlotSite[] sites = [Site(0, 0.0, 0.0, width, 0.15), Site(1, 0.3, 0.0, width, 0.15)];

        ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose(sites, (_, _) => true, 0.0);

        Assert.Equal(UrbanSlots.NearShare * 0.3, width, 9);
        Assert.Equal(2, chosen.Count);
        Assert.False(UrbanSlots.Overlap(chosen[Cells[0]], chosen[Cells[1]], 0.0, 0.0));
    }

    /// <summary>A candidate on water is skipped, and a cell with none has no block.</summary>
    [Fact]
    public void AWetCandidateIsSkipped()
    {
        SlotSite site = Site(0, 0.0, 0.0);

        ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose([site], (_, square) => square.Center.X < 0.0, 0.0);

        Assert.True(chosen[site.Cell].Center.X < 0.0);
        Assert.Empty(UrbanSlots.Choose([site], (_, _) => false, 0.0));
    }

    /// <summary>A border cell stands at its middle.</summary>
    [Fact]
    public void ABorderCellKeepsItsMiddle()
    {
        SlotSite site = Site(0, 5.0, 5.0) with { Border = true };

        ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose([site], (_, _) => true, 0.0);

        Assert.Equal(site.Center, chosen[site.Cell].Center);
    }

    /// <summary>A cell whose neighbors crowd it takes its middle at the lattice turn.</summary>
    [Fact]
    public void ACrowdedCellTakesItsFallback()
    {
        List<SlotSite> sites = [Site(0, 0.0, 0.0, 0.85, 0.0001)];
        for (int side = 0; side < 6; side++)
        {
            sites.Add(Site(side + 1, Math.Cos(side * Math.PI / 3.0), Math.Sin(side * Math.PI / 3.0), 0.85, 0.0001));
        }

        ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose(sites, (_, _) => true, 0.0);

        Assert.Equal(new SlotSquare(new WorldPoint(0.0, 0.0), 0.0, 0.85), chosen[Cells[0]]);
    }

    /// <summary>A slot across the 180th meridian falls inside the world's own range of X.</summary>
    [Fact]
    public void ASlotAcrossTheMeridianStaysInTheWorld()
    {
        SlotSite site = Site(0, 49.9, 0.0);

        for (int shift = 0; shift < 2; shift++)
        {
            double limit = shift == 0 ? 49.9 : -49.9;
            ImmutableDictionary<HexCell, SlotSquare> chosen = UrbanSlots.Choose([site], (_, square) => square.Center != site.Center && (shift == 0 || square.Center.X < 0.0), 100.0);
            Assert.All(chosen.Values, square => Assert.InRange(square.Center.X, -50.0, 50.0));
            Assert.True(shift == 0 || chosen.Values.All(square => square.Center.X < limit));
        }
    }

    /// <summary>The same sites give the same squares.</summary>
    [Fact]
    public void ChoosingTwiceGivesTheSameSquares()
    {
        SlotSite[] sites = [.. Enumerable.Range(0, 7).Select(index => Site(index, index * 0.4, 0.0, 0.3, 0.2))];

        Assert.Equal(UrbanSlots.Choose(sites, (_, _) => true, 0.0), UrbanSlots.Choose(sites, (_, _) => true, 0.0));
    }
}
