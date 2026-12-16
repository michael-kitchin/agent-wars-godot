using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests that movers on one path are drawn as one coin.</summary>
/// <remarks>
/// <para>Purpose: Another side's cargo is a second mover on its carrier's path and must not draw a second coin.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MoverGroupsTests
{
    /// <summary>The start hex.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The middle hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>The end hex.</summary>
    private static readonly HexCell C = HexCell.Parse("83194bfffffffff");

    /// <summary>The enemy.</summary>
    private static readonly Owner Enemy = Owner.Of(new SeatId(2));

    /// <summary>Makes a mover.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A mover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The unit number.</param>
    /// <param name="along">How far along the path.</param>
    private static PlaybackUnit Mover(UnitType type, int ordinal, double along)
    {
        var id = new UnitId(new SideCode(SeatKind.Ai, 2), type, ordinal);
        return new PlaybackUnit(new BoardUnit(id, Enemy, A, ordinal), [A, B, C], along, 1.0);
    }

    /// <summary>A ship and its cargo make one group.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer is not told who is aboard, so the cargo glides on the carrier's path.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One group holding both units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MoversOnTheSamePathAndTimeShareACoin()
    {
        ImmutableArray<MoverGroup> groups = MoverGroups.Of([Mover(UnitType.Naval, 1, 0.3), Mover(UnitType.Infantry, 2, 0.3)], null);

        MoverGroup group = Assert.Single(groups);
        Assert.Equal(2, group.Pile.Count);
        Assert.Equal(UnitType.Naval, group.Pile.TopType);
    }

    /// <summary>A flying mover keeps its flag in its group, and flyers do not join walkers.</summary>
    /// <remarks>
    /// <para>Purpose: The unit layer lifts a group in the arc of its flight only when the group flies.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A flying mover's group flies, and a flyer and a walker on one path make two groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGroupFliesWhenItsUnitsDo()
    {
        PlaybackUnit flyer = Mover(UnitType.Air, 1, 0.3) with { Flies = true };
        Assert.True(Assert.Single(MoverGroups.Of([flyer], null)).Flies);
        Assert.False(Assert.Single(MoverGroups.Of([Mover(UnitType.Armor, 2, 0.3)], null)).Flies);
        Assert.Equal(2, MoverGroups.Of([flyer, Mover(UnitType.Infantry, 3, 0.3)], null).Length);
    }

    /// <summary>Movers at different points stay apart.</summary>
    /// <remarks>
    /// <para>Purpose: Only a shared path and moment join movers.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Two groups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MoversAtDifferentPointsStayApart()
    {
        Assert.Equal(2, MoverGroups.Of([Mover(UnitType.Armor, 1, 0.3), Mover(UnitType.Armor, 2, 0.6)], null).Length);
    }

    /// <summary>The leg gives the two hexes and how far along it is.</summary>
    /// <remarks>
    /// <para>Purpose: The layer places the coin between two hex centers.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Halfway along two steps is the start of the second leg, and the end is the end of the last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALegIsFoundFromHowFarAlongThePathItIs()
    {
        MoverGroup middle = MoverGroups.Of([Mover(UnitType.Armor, 1, 0.5)], null)[0];
        MoverGroup end = MoverGroups.Of([Mover(UnitType.Armor, 1, 1.0)], null)[0];
        MoverGroup quarter = MoverGroups.Of([Mover(UnitType.Armor, 1, 0.25)], null)[0];

        Assert.Equal((B, C, 0.0), middle.Leg);
        Assert.Equal((B, C, 1.0), end.Leg);
        Assert.Equal((A, B, 0.5), quarter.Leg);
    }
}
