using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Tables;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests the stored facts that decide which AI sides a load asks.</summary>
/// <remarks>
/// <para>Purpose: A load must evaluate its open turn from the facts that the stopped match had, and a file without the key must load as before.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultBasisConfigTests
{
    /// <summary>The facts and the verdict come back as they were written.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of each seat, what the turn removed and destroyed, and the sides of a battle that are left alone are all that a load reads.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The facts made from the stored basis equal the first facts for each stored seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFactsComeBackAsTheyWereWritten()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredStates.TwoSeats();
        var one = new SeatId(1);
        var two = new SeatId(2);
        var unit = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 4);
        var lost = new UnitId(new SideCode(SeatKind.Ai, 2), UnitType.Naval, 9);
        HexCell cell = map.Hexes.Values.First().Cell;
        var facts = new TurnFacts(
            System.Collections.Immutable.ImmutableDictionary<SeatId, System.Collections.Immutable.ImmutableArray<UnitId>>.Empty.Add(two, [unit]).Add(one, []),
            [lost],
            System.Collections.Immutable.ImmutableDictionary<SeatId, System.Collections.Immutable.ImmutableArray<UnitId>>.Empty.Add(two, [lost]).Add(one, []),
            [new InfrastructureEvent(cell, StrikeTarget.Airport, 2, 1)],
            System.Collections.Immutable.ImmutableDictionary<SeatId, bool>.Empty.Add(one, true).Add(two, false),
            System.Collections.Immutable.ImmutableDictionary<SeatId, bool>.Empty.Add(one, false).Add(two, true));
        var basis = ConsultBasis.Of(state.TurnNumber, facts, new BattleSkips("tb-x-1-1", 3, [two]));

        ConsultBasis read = StoredStates.RoundTrip(map, state with { ConsultBasis = basis }).ConsultBasis!;
        TurnFacts back = read.ToFacts();

        Assert.Equal(state.TurnNumber, read.Turn);
        Assert.Equal([one, two], read.Seats.Select(entry => entry.Seat));
        Assert.Equal([unit], back.Combatants[two]);
        Assert.Empty(back.Combatants[one]);
        Assert.Equal([lost], back.RemovedBySeat[two]);
        Assert.Equal([lost], back.Removed);
        Assert.Equal(facts.Destroyed, back.Destroyed);
        Assert.True(back.Marched[one]);
        Assert.False(back.Marched[two]);
        Assert.True(back.Observed[two]);
        Assert.Equal(("tb-x-1-1", 3), (read.Battle!.Battle, read.Battle.Beat));
        Assert.Equal([two], read.Battle.Skipped);
    }

    /// <summary>Nothing to keep writes no key, so such a file is the one that an older program wrote.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key has a meaning: ask every led side.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No pair for null or empty facts, one pair for a seat, and null after a read of a file without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKeyIsWrittenOnlyWhenThereIsSomethingToKeep()
    {
        GameMap map = StoredStates.Map("caribbean");
        MatchState state = StoredStates.TwoSeats();
        var group = new ConsultBasisConfig();

        Assert.Empty(group.Write(map, state));
        Assert.Empty(group.Write(map, state with { ConsultBasis = ConsultBasis.Of(state.TurnNumber, TurnFacts.Empty, null) }));
        KeyValuePair<string, string> pair = Assert.Single(group.Write(map, state with { ConsultBasis = ConsultBasis.Of(state.TurnNumber, null, new BattleSkips("tb-x-1-1", 2, [])) }));
        Assert.Equal("consult_basis", pair.Key);
        Assert.Null(StoredStates.RoundTrip(map, state).ConsultBasis);
    }

    /// <summary>A value with a missing, empty or repeated part is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was changed outside the game must be refused as damaged, like any other bad value, and must not stop the load with another error.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A <see cref="MatchStorageException"/> for each text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The damaged value.</param>
    [Theory]
    [InlineData("""{""")]
    [InlineData("""{}""")]
    [InlineData("""{"turn":1,"seats":[]}""")]
    [InlineData("""{"turn":1,"seats":[{"seat":1}],"removed":[],"destroyed":[]}""")]
    [InlineData("""{"turn":1,"seats":[],"removed":[],"destroyed":[],"battle":{"battle":"tb-x-1-1","beat":2}}""")]
    public void ADamagedValueIsRefused(string json)
    {
        GameMap map = StoredStates.Map("caribbean");
        var values = new Dictionary<string, string> { ["consult_basis"] = json };
        Assert.Throws<MatchStorageException>(() => new ConsultBasisConfig().Read(values, map, StoredStates.TwoSeats()));
    }
}
