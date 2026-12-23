using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests which lost hexes the host names for a playback.</summary>
/// <remarks>
/// <para>Purpose: Proves that only a hex lost to a known controller with no unit of the seat left on it is marked, and that an observer gets the union over seats.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class LostHexMarksTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A hex that still holds a unit of the seat, or went to nobody known, is left out.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks a lost hex only where the seat has no unit at the end of the turn, and only for a loss to a named controller.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Only the empty hex taken by another seat is named, once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAnEmptyHexLostToAKnownControllerIsNamed()
    {
        MatchState state = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell held = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1))).Cell;
        HexCell[] empty = [.. maps.Map.Homes[1].Hexes.Where(cell => state.Units.All(unit => unit.Cell != cell)).Take(2)];
        Owner other = Owner.Of(new SeatId(2));
        TurnReport report = ReportOf(1, [new LostHex(held, other), new LostHex(empty[0], other), new LostHex(empty[1], null)]);

        Assert.Equal([empty[0]], LostHexMarks.Of([report], state));
    }

    /// <summary>An observer of every side gets the hexes of every seat, in hex order and without repeats.</summary>
    /// <remarks>
    /// <para>Purpose: The union over seats goes beyond the reference's single human and is listed as a deviation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both seats' hexes appear once, sorted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverGetsTheUnionOverSeats()
    {
        MatchState state = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        HexCell[] empty = [.. maps.Map.Homes[1].Hexes.Where(cell => state.Units.All(unit => unit.Cell != cell)).Take(2)];
        TurnReport first = ReportOf(1, [new LostHex(empty[1], Owner.Of(new SeatId(2)))]);
        TurnReport second = ReportOf(2, [new LostHex(empty[0], Owner.Of(new SeatId(1))), new LostHex(empty[1], Owner.Neutral)]);

        Assert.Equal([.. new[] { empty[0], empty[1] }.Order()], LostHexMarks.Of([first, second], state));
    }

    private static TurnReport ReportOf(int seat, ImmutableArray<LostHex> lost) =>
        new(new SeatId(seat), new ProductionReport(new SeatId(seat), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], lost);
}
