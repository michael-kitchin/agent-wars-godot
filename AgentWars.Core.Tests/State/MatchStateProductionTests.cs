using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the production, credit, hire and intel data of a new match.</summary>
/// <remarks>
/// <para>Purpose: Checks what a match starts with and that the production map keeps no empty entries.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Empty production, zero credits, one hire number, no intel, and the right unit numbers for each seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchStateProductionTests
{
    /// <summary>Starts a three-seat match on a small regional map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same fixture.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A map and a new match with a human, an AI and a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State) Start()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "caribbean");
        SeatKind[] kinds = [SeatKind.Human, SeatKind.Ai, SeatKind.Human];
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true), [.. kinds.Select(kind => new SeatRequest(kind))], 12345);
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()));
    }

    /// <summary>A new match has no production, no credits and no intel.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the defaults of the new data.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Empty collections, 0 credits and hire number 1 for every seat, and with fog on the hexes each seat sees at the start but no sightings of units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMatchStartsEmpty()
    {
        (_, MatchState state) = Start();
        Assert.Empty(state.Production);
        Assert.Empty(state.FortifiedCells);
        Assert.Empty(state.StandingOrders);
        Assert.All(state.Seats, seat =>
        {
            Assert.Equal(0, seat.Credits);
            Assert.Equal(1, seat.NextHireNumber);
            Assert.Empty(seat.HireOrders);
            Assert.NotEmpty(seat.Intel.Hexes);
            Assert.Empty(seat.Intel.Units);
            Assert.Empty(seat.PausedQueues);
        });
    }

    /// <summary>The unit numbers of each type count alone, for each seat.</summary>
    /// <remarks>
    /// <para>Purpose: The sequences must equal the numbers that the opening units used, and the next unit must take the one after.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: For every seat and type, the last ordinal is the highest ordinal among the seat's units, and the next unit ID follows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SequencesCountEachTypeAloneForEachSeat()
    {
        (_, MatchState state) = Start();
        foreach (MatchSeat seat in state.Seats)
        {
            MatchUnit[] own = [.. state.Units.Where(unit => unit.Owner.Seat == seat.Id)];
            foreach (IGrouping<UnitType, MatchUnit> group in own.GroupBy(unit => unit.Type))
            {
                int last = group.Max(unit => unit.Id.Ordinal);
                Assert.Equal(new UnitSequence(last, last), seat.Sequences[group.Key]);
                (UnitId id, int display, MatchSeat changed) = seat.NextUnit(group.Key);
                Assert.Equal(last + 1, id.Ordinal);
                Assert.Equal(last + 1, display);
                Assert.Equal(last + 1, changed.Sequences[group.Key].LastOrdinal);
            }

            UnitType missing = Enum.GetValues<UnitType>().First(type => own.All(unit => unit.Type != type));
            Assert.Equal(1, seat.NextUnit(missing).Id.Ordinal);
        }
    }

    /// <summary>Storing an empty production removes the hex's entry.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no empty entries pile up.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A queue is stored and then removed, and so are points and a kept item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoringAnEmptyProductionRemovesTheEntry()
    {
        (GameMap map, MatchState state) = Start();
        HexCell hex = map.Hexes.Keys.First();
        var queued = new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 0, null);
        MatchState with = state.WithProduction(hex, queued);
        Assert.Equal(queued, with.Production[hex]);
        Assert.Empty(with.WithProduction(hex, new HexProduction([], 0, null)).Production);
        Assert.Single(with.WithProduction(hex, new HexProduction([], 5, null)).Production);
        Assert.Single(with.WithProduction(hex, new HexProduction([], 0, QueueItem.Credits)).Production);
        Assert.Empty(state.WithProduction(hex, new HexProduction([], 0, null)).Production);
    }
}
