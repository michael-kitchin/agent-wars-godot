using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Outcomes;

/// <summary>Tests the facts that are built from a match and the knockout consequences.</summary>
/// <remarks>
/// <para>Purpose: Starts a match on the test map and checks the facts, then a knockout.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The expected counts, owners and hexes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchOutcomeFactsTests
{
    /// <summary>Starts a match of the given number of AI seats on the test map.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the small size and the deathmatch rule.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The map and the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State) Start(int seats)
    {
        GameMap map = TestMaps.Create();
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [.. Enumerable.Repeat(new SeatRequest(SeatKind.Ai), seats)], 3);
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()));
    }

    /// <summary>Hands every hex of one home to another seat.</summary>
    /// <remarks>
    /// <para>Purpose: Rewrites the control map.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The state with changed control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Hand(MatchState state, int from, int to) => state with
    {
        Control = state.Control.ToImmutableSortedDictionary(pair => pair.Key, pair => state.Seats[from - 1].Home.Hexes.Contains(pair.Key) ? Owner.Of(new SeatId(to)) : pair.Value),
    };

    /// <summary>A new match has no lost home and the counts of the test map.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat controls its three home hexes, each with 4 urban cells.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three city hexes, 12 cells, and nothing held by others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMatchHasNoLostHome()
    {
        (GameMap map, MatchState state) = Start(3);

        EndOfTurnFacts facts = MatchOutcomeFacts.Build(state, map);

        Assert.Equal(3, facts.Seats.Length);
        Assert.All(facts.Seats, seat =>
        {
            Assert.False(seat.HomeLost);
            Assert.Equal(3, seat.CityHexes);
            Assert.Equal(12, seat.IntactHomeUrbanCells);
            Assert.All(seat.HomeCityCellsHeldBy.Values, cells => Assert.Equal(0, cells));
        });
        Assert.Null(EndOfTurnRules.Decide(facts).Result);
    }

    /// <summary>A home that another seat holds is lost, and that seat is credited.</summary>
    /// <remarks>
    /// <para>Purpose: Hands seat 3's home to seat 1.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 3 out by seat 1, with 12 cells counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeHeldByAnotherSeatIsLostAndCredited()
    {
        (GameMap map, MatchState state) = Start(3);

        EndOfTurnFacts facts = MatchOutcomeFacts.Build(Hand(state, 3, 1), map);

        Assert.True(facts.Seats[2].HomeLost);
        Assert.Equal(0, facts.Seats[2].CityHexes);
        Assert.Equal(6, facts.Seats[0].CityHexes);
        Assert.Equal(12, facts.Seats[2].HomeCityCellsHeldBy[new SeatId(1)]);
        KnockoutDecision knockout = EndOfTurnRules.Decide(facts).Knockouts.Single();
        Assert.Equal([new SeatId(3), new SeatId(1)], [knockout.Seat, knockout.By!.Value]);
        Assert.Equal([SeatOutReason.HomeControl, SeatOutReason.NoCityHexes], knockout.Reasons);
        Assert.Equal(3, knockout.Place);
    }

    /// <summary>A seat that was knocked out earlier is left out of the facts.</summary>
    /// <remarks>
    /// <para>Purpose: Marks seat 2 as knocked out.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two seats in the facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSeatIsLeftOut()
    {
        (GameMap map, MatchState state) = Start(3);
        MatchState out2 = state with { Seats = state.Seats.SetItem(1, state.Seats[1] with { Knockout = new SeatKnockout(1, null, [SeatOutReason.HomeControl]) }) };

        Assert.Equal([new SeatId(1), new SeatId(3)], MatchOutcomeFacts.Build(out2, map).Seats.Select(seat => seat.Seat));
    }

    /// <summary>A knockout turns the seat's hexes and units Neutral and keeps everything else.</summary>
    /// <remarks>
    /// <para>Purpose: Checks owner, ID, hex, origin, mercenary flag and the other seats.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Neutral hexes and units, other seats unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutTurnsHexesAndUnitsNeutral()
    {
        (_, MatchState state) = Start(3);
        MatchUnit hired = state.Units.First(unit => unit.Owner.Seat == new SeatId(2));
        MatchState withMercenary = state with { Units = state.Units.Replace(hired, hired with { IsMercenary = true }) };

        MatchState after = KnockoutConsequences.Apply(withMercenary, new SeatId(2));

        Assert.DoesNotContain(after.Control, pair => pair.Value == Owner.Of(new SeatId(2)));
        Assert.Equal(withMercenary.Control.Count, after.Control.Count);
        Assert.All(state.Seats[1].Home.Hexes, cell => Assert.Equal(Owner.Neutral, after.Control[cell]));
        MatchUnit[] before = [.. withMercenary.Units];
        for (int index = 0; index < before.Length; index++)
        {
            MatchUnit unit = after.Units[index];
            Assert.Equal(before[index].Id, unit.Id);
            Assert.Equal(before[index].Cell, unit.Cell);
            Assert.Equal(before[index].Origin, unit.Origin);
            Assert.Equal(before[index].Owner.Seat == new SeatId(2) ? Owner.Neutral : before[index].Owner, unit.Owner);
            Assert.False(before[index].Owner.Seat == new SeatId(2) && unit.IsMercenary);
        }
    }

    /// <summary>A hex that nobody controls stays that way.</summary>
    /// <remarks>
    /// <para>Purpose: A hex with no entry gets none.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No new entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUncontrolledHexStaysUncontrolled()
    {
        (_, MatchState state) = Start(2);
        HexCell loose = state.Seats[0].Home.Hexes[0];
        MatchState without = state with { Control = state.Control.Remove(loose) };

        MatchState after = KnockoutConsequences.Apply(without, new SeatId(1));

        Assert.False(after.Control.ContainsKey(loose));
    }
}
