using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests repair in a city.</summary>
/// <remarks>
/// <para>Purpose: Holds who is repaired, what it costs and what the hex has left to build with.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: One step a turn, paid from the hex's production.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitRepairTests
{
    /// <summary>Seat 1.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The global map with seat 1 holding one of its city hexes and no units.</summary>
    /// <param name="urban">The hex's city cells.</param>
    /// <param name="airports">The hex's airports.</param>
    /// <param name="seaports">The hex's seaports.</param>
    private static (GameMap Map, MatchState State, HexCell Hex) Start(int urban = 20, int airports = 0, int seaports = 0)
    {
        GameMap map = RecordedStates.MapOf("global");
        var request = new NewMatchRequest(PlainSettings.On, [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        MatchState opening = MatchSetup.Create(map, request, new SeededRandomSources());
        HexCell hex = opening.Seats[0].Home.Hexes.First(cell => map.Hexes[cell].Role != HexRole.NeutralBorder);
        return (map, opening with
        {
            Control = opening.Control.SetItem(hex, Owner.Of(One)),
            Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(urban, airports, seaports)),
            Units = [],
        }, hex);
    }

    /// <summary>Adds a damaged unit to a state.</summary>
    /// <param name="state">The state.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="number">The unit number.</param>
    /// <param name="lost">The steps lost.</param>
    /// <param name="seat">The owning seat, or 0 for Neutral.</param>
    private static (MatchState State, MatchUnit Unit) Add(MatchState state, UnitType type, HexCell cell, int number, int lost = 1, int seat = 1)
    {
        Owner owner = seat == 0 ? Owner.Neutral : Owner.Of(new SeatId(seat));
        MatchUnit unit = MercenaryFixture.Unit(state, owner, state.Seats[Math.Max(seat, 1) - 1].Code, type, cell, number) with { StepsLost = lost };
        return (state with { Units = [.. state.Units, unit] }, unit);
    }

    /// <summary>The steps a unit has lost.</summary>
    /// <param name="state">The state.</param>
    /// <param name="unit">The unit.</param>
    private static int Lost(MatchState state, MatchUnit unit) => state.Units.Single(row => row.Id == unit.Id).StepsLost;

    /// <summary>A repair takes its price from what the queue can spend.</summary>
    [Fact]
    public void ARepairTakesItsPriceFromTheTurnsProduction()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        (state, MatchUnit unit) = Add(state, UnitType.Infantry, hex, 71);
        state = state.WithProduction(hex, new HexProduction([new QueueEntry(QueueItem.Infantry, 1)], 0, null));

        RepairResult result = UnitRepair.Run(map, state);
        (MatchState after, _) = ProductionPass.Run(map, result.State, new SeededRandomSources(), result.Spent);

        Assert.Equal(15, result.Spent[hex]);
        Assert.Equal(0, Lost(result.State, unit));
        Assert.Equal(5, after.Production[hex].StoredPoints);
    }

    /// <summary>A hex with nothing queued keeps what it had when the income covered the price.</summary>
    [Fact]
    public void AHexWithNothingQueuedKeepsItsStore()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        (state, _) = Add(state, UnitType.Infantry, hex, 71);
        state = state.WithProduction(hex, new HexProduction([], 7, null));

        RepairResult result = UnitRepair.Run(map, state);
        (MatchState after, _) = ProductionPass.Run(map, result.State, new SeededRandomSources(), result.Spent);

        Assert.Single(result.Repaired);
        Assert.Equal(7, after.Production[hex].StoredPoints);
    }

    /// <summary>A hex that cannot pay repairs nothing.</summary>
    [Fact]
    public void AHexThatCannotPayRepairsNothing()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(14);
        (state, MatchUnit unit) = Add(state, UnitType.Infantry, hex, 71);

        RepairResult result = UnitRepair.Run(map, state);

        Assert.Empty(result.Spent);
        Assert.Equal(1, Lost(result.State, unit));
    }

    /// <summary>The unit with the most steps lost is repaired first, one step, while the hex can pay.</summary>
    [Fact]
    public void TheMostDamagedUnitIsRepairedFirst()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(30);
        (state, MatchUnit light) = Add(state, UnitType.Armor, hex, 71, 1);
        (state, MatchUnit heavy) = Add(state, UnitType.Armor, hex, 72, 2);

        RepairResult result = UnitRepair.Run(map, state);

        Assert.Equal((1, 1), (Lost(result.State, heavy), Lost(result.State, light)));
        Assert.Equal(heavy.Id, Assert.Single(result.Repaired).Unit);
    }

    /// <summary>Who is never repaired.</summary>
    [Fact]
    public void UnitsThatCannotBeRepairedStayDamaged()
    {
        (GameMap map, MatchState start, HexCell hex) = Start(200);
        (MatchState carried, MatchUnit passenger) = Add(start, UnitType.Infantry, hex, 71);
        carried = carried with { Units = [passenger with { Carrier = new UnitId(carried.Seats[0].Code, UnitType.Naval, 9) }] };
        (MatchState ship, _) = Add(start, UnitType.Naval, hex, 72);
        (MatchState plane, _) = Add(start, UnitType.Air, hex, 73);
        (MatchState neutral, _) = Add(start, UnitType.Infantry, hex, 74, 1, 0);
        (MatchState shared, _) = Add(start, UnitType.Infantry, hex, 75);
        (shared, _) = Add(shared, UnitType.Infantry, hex, 76, 0, 2);
        (MatchState held, _) = Add(start with { Control = start.Control.SetItem(hex, Owner.Of(new SeatId(2))) }, UnitType.Infantry, hex, 77);
        GameMap border = map with { Hexes = map.Hexes.SetItem(hex, map.Hexes[hex] with { Role = HexRole.NeutralBorder }) };
        (MatchState infantry, _) = Add(start, UnitType.Infantry, hex, 78);

        foreach (MatchState state in (MatchState[])[carried, ship, plane, neutral, shared, held])
        {
            Assert.Empty(UnitRepair.Run(map, state).Repaired);
        }

        Assert.Empty(UnitRepair.Run(border, infantry).Repaired);
        Assert.Empty(UnitRepair.Run(map, infantry with { Settings = PlainSettings.Off }).Repaired);
        Assert.Single(UnitRepair.Run(map, infantry).Repaired);
    }
}
