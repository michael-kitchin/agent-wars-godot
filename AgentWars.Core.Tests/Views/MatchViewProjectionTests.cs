using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Checks what a seat's view holds and what it never holds.</summary>
/// <remarks>
/// <para>Purpose: A client gets only its view, so the view must change when and only when something its seat may know changes.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Two states that differ only in what a seat cannot see give the same JSON.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchViewProjectionTests
{
    /// <summary>The seat counts and the kind of the viewing seat that the hidden state test covers.</summary>
    /// <remarks>
    /// <para>Purpose: Two, four and six seats, with a human and an AI seat viewing.</para>
    /// <para>When to use: As test data.</para>
    /// <para>Expected outcome: Six cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<int, SeatKind> Cases => new()
    {
        { 2, SeatKind.Human }, { 2, SeatKind.Ai }, { 4, SeatKind.Human }, { 4, SeatKind.Ai }, { 6, SeatKind.Human }, { 6, SeatKind.Ai },
    };

    /// <summary>Starts a match in which seat 1 has the given kind and the others alternate.</summary>
    /// <remarks>
    /// <para>Purpose: A match with the given number of seats.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seat count.</param>
    /// <param name="viewer">The kind of seat 1.</param>
    /// <param name="fog">Whether fog is on.</param>
    private static MatchState Start(int seats, SeatKind viewer, bool fog = true) =>
        FogFixture.Start([viewer, .. Enumerable.Range(1, seats - 1).Select(index => index % 2 == 1 ? SeatKind.Ai : SeatKind.Human)], fog);

    /// <summary>Writes a view as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Two views are equal when their JSON is.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static string Json(MatchState state, SeatId seat) => JsonSerializer.Serialize(MatchViewProjection.For(FogFixture.Map, state, seat), ViewJson.Options);

    /// <summary>Finds a hex that a seat has not explored and that is in no home region.</summary>
    /// <remarks>
    /// <para>Purpose: The hex whose controller and fortifications the seat may not know.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A hex that is out of sight and unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="skip">How many such hexes to pass first.</param>
    private static HexCell Unknown(MatchState state, SeatId seat, int skip = 0)
    {
        SeatPerspective perspective = SeatPerspective.For(FogFixture.Map, state, seat);
        return FogFixture.Map.Hexes.Keys.Where(cell => !perspective.KnowsController(cell) && !perspective.Visible.Contains(cell) && !state.Units.Any(unit => unit.Cell == cell)).Skip(skip).First();
    }

    /// <summary>Gives a hex counts that differ from the printed ones.</summary>
    /// <remarks>
    /// <para>Purpose: A view that read the true counts of an unexplored hex would change with it.</para>
    /// <para>When to use: By <see cref="ChangeWhatIsHidden"/>.</para>
    /// <para>Expected outcome: The printed counts with one more urban cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    private static HexInfrastructure FogFixtureDamage(HexCell cell)
    {
        HexInfrastructure printed = FogFixture.Map.Hexes[cell].Infrastructure;
        return printed with { UrbanCells = printed.UrbanCells + 1 };
    }

    /// <summary>Changes everything that seat 1 cannot see.</summary>
    /// <remarks>
    /// <para>Purpose: The second state of the hidden state test.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A state that differs in a hidden unit's hex, an unexplored hex's controller and fortifications, and every other seat's credits, queues, hires, orders, intel and the seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static MatchState ChangeWhatIsHidden(MatchState state)
    {
        SeatId viewer = new(1);
        HexCell hiddenA = Unknown(state, viewer, 0);
        HexCell hiddenB = Unknown(state, viewer, 1);
        HexCell hiddenC = Unknown(state, viewer, 2);
        MatchSeat other = state.Seats[1];
        var hidden = new MatchUnit(new UnitId(other.Code, UnitType.Infantry, 90), Owner.Of(other.Id), hiddenA, new UnitOrigin(hiddenA, null, AgentWars.Core.Terrain.TerrainKind.Plains, false), 90);
        MatchState with = state with { Units = [.. state.Units, hidden], Control = state.Control.SetItem(hiddenB, Owner.Of(other.Id)) };
        MatchState changed = with with
        {
            Seed = with.Seed + 1,
            ServiceRecords = with.ServiceRecords.SetItem(hidden.Id, new AgentWars.Core.Service.ServiceRecord { Kills = 4 }),
            Units = [.. with.Units.Select(unit => unit.Id == hidden.Id ? unit with { Cell = hiddenC } : unit)],
            Control = with.Control.SetItem(hiddenB, Owner.Of(state.Seats[^1].Id)),
            FortifiedCells = with.FortifiedCells.SetItem(hiddenB, [hiddenB]),
            Infrastructure = with.Infrastructure.SetItem(hiddenC, FogFixtureDamage(hiddenC)),
            Production = with.Production.SetItem(hiddenB, new HexProduction([new QueueEntry(QueueItem.Armor, 3)], 7, QueueItem.Armor)),
            StandingOrders = with.StandingOrders.SetItem(hidden.Id, new StandingOrder
            {
                Unit = hidden.Id, Owner = hidden.Owner, Type = StandingOrderType.HoldFire, Status = StandingOrderStatus.Holding, Origin = hiddenC, CreatedTurn = 1,
                Target = null, TargetUnit = null, MaxDistance = null, AvoidsEnemies = false, Waypoints = [], WaypointIndex = 0, TurnEnds = [], TurnsRemaining = 0, NextMove = null,
            }),
        };
        return changed.WithSeat(other.Id, seat => seat with
        {
            Credits = seat.Credits + 123,
            HireOrders = [new HireOrder(1, HireKind.Raise, hiddenB, UnitType.Infantry, 2, 50, null)],
            NextHireNumber = 2,
            LastTurn = new TurnReport(other.Id, new ProductionReport(other.Id, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])
            {
                Combat = new CombatReport { MissileStrikes = [new MissileStrikeReport(Owner.Of(other.Id), hiddenB, 1, 0, 0, 0, new UnitId(other.Code, UnitType.Missile, 1), hiddenA)] },
            },
            Intel = new SeatIntel(seat.Intel.Hexes.SetItem(hiddenC, new HexIntel(false, 1)), seat.Intel.Units),
        });
    }

    /// <summary>A change in what a seat cannot see does not change its view.</summary>
    /// <remarks>
    /// <para>Purpose: The hidden state test, for a human and an AI seat with two, four and six seats.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The two views are the same JSON, and the states really differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seat count.</param>
    /// <param name="viewer">The kind of the viewing seat.</param>
    [Theory]
    [MemberData(nameof(Cases))]
    public void WhatASeatCannotSeeNeverReachesItsView(int seats, SeatKind viewer)
    {
        MatchState one = Start(seats, viewer);
        MatchState two = ChangeWhatIsHidden(one);
        Assert.NotEqual(one.Seed, two.Seed);
        Assert.Equal(Json(one, new SeatId(1)), Json(two, new SeatId(1)));
        Assert.NotEqual(Json(one, new SeatId(2)), Json(two, new SeatId(2)));
    }

    /// <summary>A view never holds the seed or another seat's private data.</summary>
    /// <remarks>
    /// <para>Purpose: A direct check on the text of a view, with fog on and off.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seed, other seats' credits and hire orders are not in the text, and the seat's own credits are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AViewHoldsNoSeedAndNoOtherSeatsPrivateData(bool fog)
    {
        MatchState state = Start(3, SeatKind.Human, fog).WithSeat(new SeatId(1), seat => seat with { Credits = 4242 }).WithSeat(new SeatId(2), seat => seat with { Credits = 777_001, HireOrders = [new HireOrder(1, HireKind.Raise, seat.Home.Hexes[0], UnitType.Infantry, 1, 40, null)] });
        string json = Json(state with { Seed = 987_654_321 }, new SeatId(1));
        Assert.DoesNotContain("987654321", json, StringComparison.Ordinal);
        Assert.DoesNotContain("777001", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Number\":1,\"Kind\":\"Raise\"", json, StringComparison.Ordinal);
        Assert.Contains("\"Credits\":4242", json, StringComparison.Ordinal);
    }

    /// <summary>An explored hex out of sight shows its current controller after a capture.</summary>
    /// <remarks>
    /// <para>Purpose: The user's decision that every seat, human or AI, learns the current controller and fortifications of the hexes it has explored, and not the units on them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The controller and the fortified count follow the match, the unit does not show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewer">The kind of the viewing seat.</param>
    [Theory]
    [InlineData(SeatKind.Human)]
    [InlineData(SeatKind.Ai)]
    public void AnExploredHexOutOfSightShowsItsCurrentControllerAndFortifications(SeatKind viewer)
    {
        MatchState start = Start(3, viewer);
        HexCell far = Unknown(start, new SeatId(1));
        MatchState explored = start.WithSeat(new SeatId(1), seat => seat with { Intel = new SeatIntel(seat.Intel.Hexes.SetItem(far, new HexIntel(false, 1)), seat.Intel.Units) });
        MatchSeat other = explored.Seats[1];
        var unit = new MatchUnit(new UnitId(other.Code, UnitType.Infantry, 90), Owner.Of(other.Id), far, new UnitOrigin(far, null, AgentWars.Core.Terrain.TerrainKind.Plains, false), 90);
        MatchState captured = explored with { Units = [.. explored.Units, unit], Control = explored.Control.SetItem(far, Owner.Of(other.Id)), FortifiedCells = explored.FortifiedCells.SetItem(far, [far]) };
        MatchView view = MatchViewProjection.For(FogFixture.Map, captured, new SeatId(1));
        Assert.Contains(view.Controllers, row => row.Cell == far && row.Owner == Owner.Of(other.Id));
        Assert.Contains(view.Fortifications, row => row.Cell == far && row.Count == 1);
        Assert.DoesNotContain(view.OtherUnits, row => row.Id == unit.Id);
        MatchState retaken = captured with { Control = captured.Control.SetItem(far, Owner.Of(captured.Seats[2].Id)), FortifiedCells = captured.FortifiedCells.Remove(far) };
        MatchView later = MatchViewProjection.For(FogFixture.Map, retaken, new SeatId(1));
        Assert.Contains(later.Controllers, row => row.Cell == far && row.Owner == Owner.Of(captured.Seats[2].Id));
        Assert.DoesNotContain(later.Fortifications, row => row.Cell == far);
    }

    /// <summary>A seat learns its own units' birth hexes and the flag code of every unit it sees, and never an enemy's birth hex.</summary>
    /// <remarks>
    /// <para>Purpose: A birth hex tells a player more than the flag does, so only the code of the flag goes out for another seat's unit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An own unit holds both values. A seen enemy that has moved away from its birth hex holds the code, and the JSON of its row has neither its birth hex nor a birth property.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OwnUnitsCarryTheirBirthHexAndEveryUnitItsFlagCode()
    {
        MatchState state = Start(3, SeatKind.Human, fog: false);
        MatchUnit mine = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)));
        MatchUnit theirs = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)));
        HexCell birth = theirs.Cell;
        HexCell elsewhere = state.Units.Select(unit => unit.Cell).First(cell => cell != birth);
        MatchUnit moved = theirs with
        {
            Cell = elsewhere,
            Origin = new UnitOrigin(birth, null, AgentWars.Core.Terrain.TerrainKind.Plains, false) { Area = new OriginArea("UA-40", "Sevastopol", "RU", "UA-40") },
        };
        MatchUnit mineWithFlag = mine with { Origin = mine.Origin with { Area = null, Country = new BirthCountry("France", "FR") } };
        MatchState changed = state with { Units = [.. state.Units.Select(unit => unit.Id == theirs.Id ? moved : unit.Id == mine.Id ? mineWithFlag : unit)] };

        MatchView view = MatchViewProjection.For(FogFixture.Map, changed, new SeatId(1));

        OwnUnit own = view.Own.Units.Single(unit => unit.Id == mine.Id);
        Assert.Equal(mine.Origin.StrategicCell, own.BirthCell);
        Assert.Equal("FR", own.OriginCode);
        Assert.Equal("France", own.BirthPlace);
        Assert.Equal(mine.Origin.Terrain, own.BirthTerrain);
        SeenUnit seen = view.OtherUnits.Single(unit => unit.Id == theirs.Id);
        Assert.Equal("UA-40", seen.OriginCode);
        string row = JsonSerializer.Serialize(seen, ViewJson.Options);
        Assert.DoesNotContain(birth.ToString(), row, StringComparison.Ordinal);
        Assert.DoesNotContain("birth", row, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sevastopol", row, StringComparison.Ordinal);
    }

    /// <summary>A seat's view says whether it fought a battle this turn, and no other seat's view does.</summary>
    /// <remarks>
    /// <para>Purpose: The marker of a battle must go away for a seat that has had its one battle of the turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for the seat that fought, false in every other seat's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewSaysWhetherTheSeatFoughtThisTurn()
    {
        MatchState state = Start(3, SeatKind.Human, fog: false) with { FoughtThisTurn = [new SeatId(1)] };

        Assert.True(MatchViewProjection.For(FogFixture.Map, state, new SeatId(1)).Own.FoughtThisTurn);
        Assert.False(MatchViewProjection.For(FogFixture.Map, state, new SeatId(2)).Own.FoughtThisTurn);
        Assert.False(MatchViewProjection.For(FogFixture.Map, state with { FoughtThisTurn = [] }, new SeatId(1)).Own.FoughtThisTurn);
    }

    /// <summary>City counts show with a turn limit and once a match has ended, and not otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: The counts are public in a match with a limit and in any finished match, and absent while a match without a limit goes on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null without a limit while it goes on, one count for each seat with a limit or after the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CityCountsAppearWithATurnLimitOrAfterTheEnd()
    {
        MatchState state = Start(3, SeatKind.Human);
        Assert.Null(MatchViewProjection.For(FogFixture.Map, state, new SeatId(1)).CityCounts);
        MatchState limited = state with { Settings = state.Settings with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30) } };
        ImmutableArray<SeatCityCount>? counts = MatchViewProjection.For(FogFixture.Map, limited, new SeatId(1)).CityCounts;
        Assert.Equal(3, counts?.Length);
        MatchState ended = state with { Phase = MatchPhase.Ended, Result = new MatchResult(GameEndReason.MutualElimination, null) };
        Assert.Equal(3, MatchViewProjection.For(FogFixture.Map, ended, new SeatId(1)).CityCounts?.Length);
    }

    /// <summary>A knocked-out seat has the same projection as any other seat.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out has no units and no new intel, and its last report still reaches it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A view with no own units, the knockout in the seat list and the last report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AKnockedOutSeatGetsTheOrdinaryProjection(bool fog)
    {
        MatchState state = Start(3, SeatKind.Human, fog);
        var report = new AgentWars.Core.Turns.TurnReport(new SeatId(1), new ProductionReport(new SeatId(1), ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);
        MatchState out1 = state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(2, null, []), LastTurn = report, Intel = SeatIntel.Empty });
        out1 = out1 with { Units = [.. out1.Units.Where(unit => unit.Owner != Owner.Of(new SeatId(1)))] };
        MatchView view = MatchViewProjection.For(FogFixture.Map, out1, new SeatId(1));
        Assert.Empty(view.Own.Units);
        Assert.Equal(report, view.Own.LastTurn);
        Assert.Equal(2, view.Seats[0].Knockout?.Turn);
        Assert.Empty(view.HexSightings);
        Assert.DoesNotContain(view.OtherUnits, row => row.Owner == Owner.Of(new SeatId(1)));
    }

    /// <summary>With fog off a view shows every unit and no intel.</summary>
    /// <remarks>
    /// <para>Purpose: Fog off removes sight limits and nothing else.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every other unit appears, no intel rows exist, and another seat's private data still does not show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithFogOffAViewHasEveryUnitAndNoOtherSeatsPrivateData()
    {
        MatchState state = Start(3, SeatKind.Human, fog: false);
        MatchView view = MatchViewProjection.For(FogFixture.Map, state, new SeatId(1));
        Assert.Equal(state.Units.Count(unit => unit.Owner != Owner.Of(new SeatId(1))), view.OtherUnits.Length);
        Assert.Empty(view.HexSightings);
        Assert.Empty(view.UnitSightings);
        MatchState changed = state.WithSeat(new SeatId(2), seat => seat with { Credits = seat.Credits + 5, HireOrders = [new HireOrder(1, HireKind.Raise, seat.Home.Hexes[0], UnitType.Infantry, 1, 40, null)] }) with { Seed = 1 };
        Assert.Equal(Json(state, new SeatId(1)), Json(changed, new SeatId(1)));
    }

    /// <summary>A rehire of a Neutral unit that is hidden reads as one that is not there.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal must not depend on what the seat cannot see.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same text with and without the hidden unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARehireRefusalIsTheSameWithAndWithoutAHiddenUnit()
    {
        MatchState state = Start(3, SeatKind.Human).WithSeat(new SeatId(1), seat => seat with { Credits = 10_000 });
        HexCell far = Unknown(state, new SeatId(1));
        MatchUnit hidden = FogFixture.NeutralUnit(state.Seats[1], 90, far);
        MatchState with = state with { Units = [.. state.Units, hidden] };
        var edit = new AgentWars.Core.Edits.PlaceHireEdit(HireKind.Rehire, far, UnitType.Infantry, 1, hidden.Id);
        AgentWars.Core.Edits.EditResult shown = AgentWars.Core.Edits.SeatEdits.Apply(FogFixture.Map, with, new SeatId(1), edit);
        AgentWars.Core.Edits.EditResult missing = AgentWars.Core.Edits.SeatEdits.Apply(FogFixture.Map, state, new SeatId(1), edit);
        Assert.NotNull(shown.Refusal);
        Assert.Equal(missing.Refusal, shown.Refusal);
    }

    /// <summary>A standing order of a unit that no longer exists is left out of the view.</summary>
    /// <remarks>
    /// <para>Purpose: A unit lost in combat keeps its standing order in the state until its owner's next refresh, and the seat must not see it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The view lists the order only while the unit exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandingOrderOfALostUnitIsNotShown()
    {
        MatchState state = Start(2, SeatKind.Human, fog: false);
        MatchUnit unit = state.Units.First(candidate => candidate.Owner == Owner.Of(new SeatId(1)));
        state = state with
        {
            StandingOrders = state.StandingOrders.SetItem(unit.Id, new StandingOrder
            {
                Unit = unit.Id, Owner = unit.Owner, Type = StandingOrderType.HoldFire, Status = StandingOrderStatus.Holding, Origin = unit.Cell, CreatedTurn = 1,
                Target = null, TargetUnit = null, MaxDistance = null, AvoidsEnemies = false, Waypoints = [], WaypointIndex = 0, TurnEnds = [], TurnsRemaining = 0, NextMove = null,
            }),
        };
        Assert.Single(MatchViewProjection.For(FogFixture.Map, state, new SeatId(1)).Own.StandingOrders);
        MatchState lost = state with { Units = [.. state.Units.Where(candidate => candidate.Id != unit.Id)] };
        Assert.Empty(MatchViewProjection.For(FogFixture.Map, lost, new SeatId(1)).Own.StandingOrders);
    }

    /// <summary>A hex whose counts differ from the printed ones shows as damage only where the seat has explored it.</summary>
    /// <remarks>
    /// <para>Purpose: Damage follows the rule for the controller and the fortifications of a hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An unexplored hex shows no damage, and an explored one shows its current counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DamageShowsOnlyWhereTheSeatHasExplored()
    {
        MatchState state = Start(2, SeatKind.Human);
        HexCell hidden = Unknown(state, new SeatId(1));
        MatchState damaged = state with { Infrastructure = state.Infrastructure.SetItem(hidden, FogFixtureDamage(hidden)) };
        Assert.DoesNotContain(MatchViewProjection.For(FogFixture.Map, damaged, new SeatId(1)).Damage, row => row.Cell == hidden);
        MatchState explored = damaged.WithSeat(new SeatId(1), seat => seat with { Intel = new SeatIntel(seat.Intel.Hexes.SetItem(hidden, new HexIntel(false, 1)), seat.Intel.Units) });
        Assert.Equal(FogFixtureDamage(hidden), Assert.Single(MatchViewProjection.For(FogFixture.Map, explored, new SeatId(1)).Damage, row => row.Cell == hidden).Infrastructure);
    }
}
