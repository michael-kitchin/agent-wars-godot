using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Tests the road and railway links of battle cells.</summary>
/// <remarks>
/// <para>Purpose: Ports the 11 cases of the reference's <c>tacticalTransportLink.test.ts</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RoadRailLinksTests
{
    /// <summary>The set of rubble cells that no case uses.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases have no rubble.</para>
    /// <para>When to use: As the rubble argument.</para>
    /// <para>Expected outcome: Empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableSortedSet<HexCell> NoRubble = [];

    /// <summary>The precomputed adjacency equals the live neighbors of every cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case, on a disk of two steps.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal lists for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAdjacencyMatchesTheLiveNeighborsOfEveryCell()
    {
        HexCell center = BattleHexFixtures.Cell(48, 58);
        HashSet<HexCell> footprint = [.. HexGrid.Disk(center, 2)];

        Dictionary<HexCell, ImmutableArray<HexCell>> adjacency = RoadRailLinks.Adjacency([.. footprint]);

        Assert.All(footprint, cell => Assert.Equal(RoadRailLinks.NeighborsIn(cell, footprint), adjacency[cell]));
        Assert.Equal(footprint.Count, adjacency.Count);
    }

    /// <summary>The ordered neighbors are the ring of the disk without the center.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case. Includes a pentagon, whose ring has five cells.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The disk order, never sorted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOrderedNeighborsAreTheRingWithoutTheCenter()
    {
        HexCell center = BattleHexFixtures.Cell(45, 55);
        HexCell pentagon = HexGrid.Pentagons(4)[0];

        Assert.Equal(HexGrid.Disk(center, 1).Where(cell => cell != center), RoadRailLinks.Neighbors(center));
        Assert.Equal(5, RoadRailLinks.Neighbors(pentagon).Length);
    }

    /// <summary>The slot index agrees with the ring order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The index of the neighbor, and null for a cell that is not a neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSlotIndexAgreesWithTheRingOrder()
    {
        HexCell from = BattleHexFixtures.Cell(46, 56);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);

        Assert.Equal(RoadRailLinks.Neighbors(from).IndexOf(to), RoadRailLinks.SlotIndex(from, to));
        Assert.Null(RoadRailLinks.SlotIndex(from, from));
    }

    /// <summary>An edge is active when only the leaving cell marks it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEdgeIsActiveWhenOnlyTheLeavingCellMarksIt()
    {
        HexCell from = BattleHexFixtures.Cell(47, 57);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);
        int slot = RoadRailLinks.Neighbors(from).IndexOf(to);
        Dictionary<HexCell, TransportMasks> lines = Overlay([from, to], (from, BattleHexFixtures.Slots(from, index => index == slot), BattleHexFixtures.Slots(from, _ => false)), (to, BattleHexFixtures.Slots(to, _ => false), BattleHexFixtures.Slots(to, _ => false)));

        Assert.True(RoadRailLinks.EdgeActive(from, to, lines, NoRubble));
    }

    /// <summary>An edge is not active when only the other cell marks it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifth case, the reciprocal-only mark.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEdgeIsNotActiveWhenOnlyTheOtherCellMarksIt()
    {
        HexCell from = BattleHexFixtures.Cell(48, 58);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);
        int back = RoadRailLinks.Neighbors(to).IndexOf(from);
        Dictionary<HexCell, TransportMasks> lines = Overlay([from, to], (from, BattleHexFixtures.Slots(from, _ => false), BattleHexFixtures.Slots(from, _ => false)), (to, BattleHexFixtures.Slots(to, index => index == back), BattleHexFixtures.Slots(to, _ => false)));

        Assert.False(RoadRailLinks.EdgeActive(from, to, lines, NoRubble));
    }

    /// <summary>A mask of the wrong length makes no edge active.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMaskOfTheWrongLengthMakesNoEdgeActive()
    {
        HexCell from = BattleHexFixtures.Cell(49, 59);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);
        int wrong = RoadRailLinks.Neighbors(from).Length - 1;
        var lines = new Dictionary<HexCell, TransportMasks>
        {
            [from] = new TransportMasks([.. Enumerable.Range(0, wrong).Select(index => index == Math.Min(RoadRailLinks.Neighbors(from).IndexOf(to), wrong - 1))], [.. Enumerable.Repeat(false, wrong)]),
        };

        Assert.False(RoadRailLinks.EdgeActive(from, to, lines, NoRubble));
    }

    /// <summary>The middle cell marking both sides is a continuous line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's seventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMiddleCellMarkingBothSidesIsContinuous()
    {
        (HexCell previous, HexCell current, HexCell next) = Three(50, 60);
        ImmutableArray<HexCell> ring = RoadRailLinks.Neighbors(current);
        int inbound = ring.IndexOf(previous);
        int outbound = ring.IndexOf(next);
        Dictionary<HexCell, TransportMasks> lines = Overlay([previous, current, next], (current, BattleHexFixtures.Slots(current, index => index == inbound || index == outbound), BattleHexFixtures.Slots(current, _ => false)));

        Assert.True(RoadRailLinks.InteriorContinuityOnCurrent(previous, current, next, lines, NoRubble));
    }

    /// <summary>The middle cell marking only the inbound side is not continuous.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's eighth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMiddleCellMarkingOnlyTheInboundSideIsNotContinuous()
    {
        (HexCell previous, HexCell current, HexCell next) = Three(51, 61);
        int inbound = RoadRailLinks.Neighbors(current).IndexOf(previous);
        Dictionary<HexCell, TransportMasks> lines = Overlay([previous, current, next], (current, BattleHexFixtures.Slots(current, index => index == inbound), BattleHexFixtures.Slots(current, _ => false)));

        Assert.False(RoadRailLinks.InteriorContinuityOnCurrent(previous, current, next, lines, NoRubble));
    }

    /// <summary>The speed multiplier prefers a railway to a road.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's ninth case: road 2, railway 3, and both gives 3.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2, 3 and 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSpeedMultiplierPrefersARailwayToARoad()
    {
        HexCell from = BattleHexFixtures.Cell(52, 62);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);
        int toward = RoadRailLinks.Neighbors(from).IndexOf(to);
        int back = RoadRailLinks.Neighbors(to).IndexOf(from);
        (HexCell, ImmutableArray<bool>, ImmutableArray<bool>) target = (to, BattleHexFixtures.Slots(to, index => index == back), BattleHexFixtures.Slots(to, _ => false));
        ImmutableArray<bool> marked = BattleHexFixtures.Slots(from, index => index == toward);
        ImmutableArray<bool> off = BattleHexFixtures.Slots(from, _ => false);

        Assert.Equal(RoadRailLinks.RoadMultiplier, RoadRailLinks.StepSpeedMultiplier(from, to, Overlay([from, to], (from, marked, off), target), NoRubble));
        Assert.Equal(RoadRailLinks.RailMultiplier, RoadRailLinks.StepSpeedMultiplier(from, to, Overlay([from, to], (from, off, marked), target), NoRubble));
        Assert.Equal(RoadRailLinks.RailMultiplier, RoadRailLinks.StepSpeedMultiplier(from, to, Overlay([from, to], (from, marked, marked), target), NoRubble));
    }

    /// <summary>A pair of cells on a line allows a step although the shared side is unmarked.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tenth case: the any-side rule against the edge rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The edge is not active, and the step is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APairOnALineAllowsAStepWhenTheSharedSideIsUnmarked()
    {
        HexCell from = BattleHexFixtures.Cell(74, 84);
        HexCell to = BattleHexFixtures.FirstNeighbor(from);
        int toward = RoadRailLinks.Neighbors(from).IndexOf(to);
        int ringLength = RoadRailLinks.Neighbors(from).Length;
        int back = RoadRailLinks.Neighbors(to).IndexOf(from);
        Dictionary<HexCell, TransportMasks> lines = Overlay([from, to], (from, BattleHexFixtures.Slots(from, index => index == (toward + 1) % ringLength), BattleHexFixtures.Slots(from, _ => false)), (to, BattleHexFixtures.Slots(to, index => index == back), BattleHexFixtures.Slots(to, _ => false)));

        Assert.False(RoadRailLinks.EdgeActive(from, to, lines, NoRubble));
        Assert.True(RoadRailLinks.PairAllowsStep(from, to, lines, NoRubble));
    }

    /// <summary>The march continuity does not need the middle cell to mark both slots.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's eleventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The middle-cell rule is false and the march rule is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMarchContinuityNeedsNoMarkOnBothSlotsOfTheMiddleCell()
    {
        (HexCell previous, HexCell current, HexCell next) = Three(75, 85);
        int inbound = RoadRailLinks.Neighbors(current).IndexOf(previous);
                Dictionary<HexCell, TransportMasks> lines = Overlay(
            [previous, current, next],
            (previous, BattleHexFixtures.Slots(previous, index => index == RoadRailLinks.Neighbors(previous).IndexOf(current)), NoSides(previous)),
            (current, BattleHexFixtures.Slots(current, index => index == inbound), NoSides(current)),
            (next, BattleHexFixtures.Slots(next, index => index == RoadRailLinks.Neighbors(next).IndexOf(current)), NoSides(next)));

        Assert.False(RoadRailLinks.InteriorContinuityOnCurrent(previous, current, next, lines, NoRubble));
        Assert.True(RoadRailLinks.InteriorContinuity(previous, current, next, lines, NoRubble));
    }

    /// <summary>Rubble cuts a line and a pair that returns to its start has no continuity.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the rubble and same-cell exits that the reference's functions share.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for rubble on either cell and for the same outer cell twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleCutsALineAndAReturnHasNoContinuity()
    {
        ImmutableArray<HexCell> line = BattleHexFixtures.Line(2);
        Dictionary<HexCell, TransportMasks> lines = BattleHexFixtures.RoadOn(line);
        ImmutableSortedSet<HexCell> rubble = [line[1]];

        Assert.True(RoadRailLinks.PairAllowsStep(line[0], line[1], lines, NoRubble));
        Assert.False(RoadRailLinks.PairAllowsStep(line[0], line[1], lines, rubble));
        Assert.False(RoadRailLinks.InteriorContinuity(line[0], line[1], line[0], lines, NoRubble));
        Assert.Equal(1, RoadRailLinks.StepSpeedMultiplier(line[0], line[1], lines, rubble));
    }

    /// <summary>Gives a side list with no side set.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cases build an empty list of the ring length.</para>
    /// <para>When to use: By the continuity case.</para>
    /// <para>Expected outcome: All false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell whose ring gives the length.</param>
    private static ImmutableArray<bool> NoSides(HexCell cell) => BattleHexFixtures.Slots(cell, _ => false);

    /// <summary>Gives three cells in a row where the middle has a neighbor other than the first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cases pick the previous cell, its first neighbor and the first other neighbor of that.</para>
    /// <para>When to use: By the continuity cases.</para>
    /// <para>Expected outcome: Previous, current and next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude of the previous cell.</param>
    /// <param name="longitude">The longitude of the previous cell.</param>
    private static (HexCell Previous, HexCell Current, HexCell Next) Three(double latitude, double longitude)
    {
        HexCell previous = BattleHexFixtures.Cell(latitude, longitude);
        HexCell current = BattleHexFixtures.FirstNeighbor(previous);
        HexCell next = RoadRailLinks.Neighbors(current).First(cell => cell != previous);
        return (previous, current, next);
    }

    /// <summary>Builds the masks of a footprint from overlays.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases, which all use the footprint overlay builder.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The masks by cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="footprint">The footprint cells.</param>
    /// <param name="overlays">The overlays.</param>
    private static Dictionary<HexCell, TransportMasks> Overlay(HexCell[] footprint, params (HexCell Cell, ImmutableArray<bool> Road, ImmutableArray<bool> Rail)[] overlays) =>
        RoadRailLinks.FootprintMasks(footprint.ToHashSet(), overlays);
}
