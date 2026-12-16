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
    /// <summary>The human seat, whose numbers most cases read.</summary>
    /// <remarks>
    /// <para>Purpose: Seat 1 of the fixture's match.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>The first AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A second side to compare with, or to knock out.</para>
    /// <para>When to use: By the stored points and knockout cases.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Two = new(2);

    /// <summary>Opens a match with one human and two AI sides, without fog.</summary>
    /// <remarks>
    /// <para>Purpose: The state of every case, on its first turn.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The map and its opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State) Start() => MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

    /// <summary>Reads one seat's row from a state.</summary>
    /// <remarks>
    /// <para>Purpose: The cases check one side at a time, at turn 1 with no model cost.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The seat's row of side statistics.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to read.</param>
    /// <param name="seat">The seat whose row is wanted.</param>
    private static SideStatistics Of(GameMap map, MatchState state, SeatId seat) =>
        SideStatisticsReader.Read(map, state, 1, _ => 0).Single(row => row.Seat == seat);

    /// <summary>Built units and mercenaries are counted in separate tallies.</summary>
    /// <remarks>
    /// <para>Purpose: The built units and mercenary units charts must not count a unit twice.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A hired armor counts only as a mercenary, and a built missile only as a built unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>A mercenary missile is not counted.</summary>
    /// <remarks>
    /// <para>Purpose: The mercenary units chart has no missile series, as in the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The mercenary tally's missile count stays zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMercenaryTallyHasNoMissiles()
    {
        (GameMap map, MatchState opening) = Start();
        HexCell cell = MercenaryFixture.OpenHex(map, opening);
        MatchUnit missile = MercenaryFixture.Unit(opening, Owner.Of(One), opening.Seats[0].Code, UnitType.Missile, cell, 81, mercenary: true);

        SideStatistics row = Of(map, opening with { Units = [.. opening.Units, missile] }, One);

        Assert.Equal(0, row.MercenaryUnits.Missile);
    }

    /// <summary>A neutral border hex counts as held but yields no production.</summary>
    /// <remarks>
    /// <para>Purpose: Production follows the production rules, which leave neutral border hexes out.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One more hex held, and the same production per turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Production reads a hex's stored infrastructure, and a negative count adds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Damage changes what a hex yields, so the chart must read the state and not the map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three urban cells add three points, and minus two adds none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Stored points are summed over the hexes a side controls.</summary>
    /// <remarks>
    /// <para>Purpose: Points stored in another side's hex belong to that side.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seven points for seat 1 and five for seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The credits and upkeep come from the seat and the hire rules.</summary>
    /// <remarks>
    /// <para>Purpose: The charts must show the same upkeep that the hire rules charge.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat's credits, and the upkeep that the hire fees give, which is above zero with a hired unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Every seat gets a row, and a knocked-out seat is marked out.</summary>
    /// <remarks>
    /// <para>Purpose: The charts keep drawing a side after its knockout, as the reference does.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three rows in seat order with the turn and the cost given, the second marked out, and no units lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
