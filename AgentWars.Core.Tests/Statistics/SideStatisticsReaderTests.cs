using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Statistics;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Statistics;

/// <summary>Tests the reading of every side's numbers from a state.</summary>
/// <remarks>
/// <para>Purpose: Checks the unit tallies, hexes, production, stored points, credits and upkeep against the rules they come from.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideStatisticsReaderTests
{
    private static readonly SeatId One = new(1);

    private static readonly SeatId Two = new(2);

    private static (GameMap Map, MatchState State) Start() => MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

    private static SideStatistics Of(GameMap map, MatchState state, SeatId seat) =>
        SideStatisticsReader.Read(map, state, 1, _ => 0).Single(row => row.Seat == seat);

    [Fact]
    public void BuiltUnitsAndMercenariesAreCountedApartByType()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit hired = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Armor, cell, 80, mercenary: true);
        MatchUnit missile = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 81);
        MatchState state = opening with { Units = [.. opening.Units, hired, missile] };

        SideStatistics row = Of(map, state, One);

        Assert.Equal(opening.Units.Count(unit => unit.Owner.Seat == One && unit.Type == UnitType.Armor), row.BuiltUnits.Armor);
        Assert.Equal(1, row.BuiltUnits.Missile);
        Assert.Equal(new UnitTally(0, 1, 0, 0, 0), row.MercenaryUnits);
        Assert.Equal(opening.Units.Count(unit => unit.Owner.Seat == One) + 1, row.BuiltUnits.Total);
    }

    [Fact]
    public void AMercenaryTallyHasNoMissiles()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit missile = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 81, mercenary: true);

        SideStatistics row = Of(map, opening with { Units = [.. opening.Units, missile] }, One);

        Assert.Equal(0, row.MercenaryUnits.Missile);
    }

    [Fact]
    public void ANeutralBorderHexAddsNoProduction()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell border = map.Hexes.Values.First(hex => hex.Role == HexRole.NeutralBorder && hex.Infrastructure.UrbanCells > 0 && opening.Control.GetValueOrDefault(hex.Cell) != Owner.Of(One)).Cell;
        SideStatistics before = Of(map, opening, One);

        SideStatistics row = Of(map, opening with { Control = opening.Control.SetItem(border, Owner.Of(One)) }, One);

        Assert.Equal(before.ProductionPerTurn, row.ProductionPerTurn);
        Assert.Equal(before.Hexes + 1, row.Hexes);
    }

    [Fact]
    public void ADamagedHexUsesItsStoredInfrastructureAndANegativeCountGivesZero()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell home = opening.Seats[0].Home.Hexes.First(cell => map.Hexes[cell].Role != HexRole.NeutralBorder && opening.Control.GetValueOrDefault(cell) == Owner.Of(One));
        int others = Of(map, opening with { Infrastructure = opening.Infrastructure.SetItem(home, new HexInfrastructure(0, 0, 0)) }, One).ProductionPerTurn;

        int damaged = Of(map, opening with { Infrastructure = opening.Infrastructure.SetItem(home, new HexInfrastructure(3, 0, 0)) }, One).ProductionPerTurn;
        int negative = Of(map, opening with { Infrastructure = opening.Infrastructure.SetItem(home, new HexInfrastructure(-2, 0, 0)) }, One).ProductionPerTurn;

        Assert.Equal(others + 3, damaged);
        Assert.Equal(others, negative);
    }

    [Fact]
    public void StoredPointsCountOnlyControlledHexes()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell mine = opening.Control.First(pair => pair.Value == Owner.Of(One)).Key;
        HexCell theirs = opening.Control.First(pair => pair.Value == Owner.Of(Two)).Key;
        MatchState state = opening
            .WithProduction(mine, new(opening.Production.GetValueOrDefault(mine)?.Queue ?? [], 7, null))
            .WithProduction(theirs, new(opening.Production.GetValueOrDefault(theirs)?.Queue ?? [], 5, null));

        Assert.Equal(7, Of(map, state, One).StoredPoints);
        Assert.Equal(5, Of(map, state, Two).StoredPoints);
    }

    [Fact]
    public void CreditsAndUpkeepAgreeWithTheHireRules()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit hired = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Infantry, cell, 80, mercenary: true);
        MatchState state = MercenaryFixture.WithCredits(opening with { Units = [.. opening.Units, hired] }, One, 123);

        SideStatistics row = Of(map, state, One);

        Assert.Equal(123, row.Treasury);
        Assert.Equal(HireFees.Upkeep(map, state, One).Upkeep, row.UpkeepPerTurn);
        Assert.True(row.UpkeepPerTurn > 0);
    }

    [Fact]
    public void AKnockedOutSeatIsStillListedAndMarkedOut()
    {
        (GameMap map, MatchState opening) = Start();
        MatchState state = opening.WithSeat(Two, seat => seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) });

        IReadOnlyList<SideStatistics> rows = SideStatisticsReader.Read(map, state, 4, seat => seat.Number * 0.5);

        Assert.Equal([1, 2, 3], rows.Select(row => row.Seat.Number));
        Assert.Equal([false, true, false], rows.Select(row => row.IsOut));
        Assert.All(rows, row => Assert.Null(row.UnitsLost));
        Assert.All(rows, row => Assert.Equal(4, row.TurnNumber));
        Assert.Equal([0.5, 1.0, 1.5], rows.Select(row => row.CostUsd));
    }
}
