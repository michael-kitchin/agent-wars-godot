using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Tests the check of explicit moves.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's move check cases, including the armor stop case, for seats of any kind.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's texts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MoveRulesTests
{
    /// <summary>Seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that sends moves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Places a unit of seat 1 on a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state and the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (MatchState State, MatchUnit Unit) With(MatchState state, UnitType type, HexCell cell)
    {
        MatchUnit unit = MercenaryFixture.Unit(state, Owner.Of(One), state.Seats[0].Code, type, cell, 90);
        return (state with { Units = state.Units.Add(unit) }, unit);
    }

    /// <summary>Armor may not hop past a hex where it stops, but may stop there.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the armor move ends case, with a chain found on the map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The armor text for the far hex and no text for the stop hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorMayNotHopPastAStopButMayStopThere()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        var ground = new MovementGround(map, opening.Infrastructure);
        foreach (StrategicHex stop in map.Hexes.Values.Where(hex => hex.Traits.EndsArmorMove))
        {
            foreach (HexCell origin in HexGrid.Disk(stop.Cell, 1).Where(cell => cell != stop.Cell && map.Hexes.ContainsKey(cell)))
            {
                foreach (HexCell far in HexGrid.Disk(stop.Cell, 1).Where(cell => cell != stop.Cell && cell != origin && map.Hexes.ContainsKey(cell) && HexLines.Distance(origin, cell) == 2))
                {
                    (MatchState state, MatchUnit armor) = With(opening, UnitType.Armor, origin);
                    if (HexLines.StraightPath(origin, far) is not { } path || !path.Contains(stop.Cell) || !LandMovement.CanOccupy(ground, far) || !LandMovement.CanStep(ground, origin, stop.Cell) || !LandMovement.CanStep(ground, stop.Cell, far))
                    {
                        continue;
                    }

                    Assert.Equal(MoveRules.ArmorMoveEnds, MoveRules.Check(map, state, One, new UnitMove(armor.Id, far)));
                    Assert.Null(MoveRules.Check(map, state, One, new UnitMove(armor.Id, stop.Cell)));
                    return;
                }
            }
        }

        Assert.Fail("The map has no chain of three land hexes with a stop in the middle.");
    }

    /// <summary>Every hex in the one-turn destinations is a legal move, on the whole global map.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the check never refuses a hex that the destinations list offers, including armor moves whose straight line crosses a blocked hex. The global map holds pentagons, where a straight distance or line does not exist for some pairs.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No refusal for infantry, armor and ships, and at least one armor move whose straight line is blocked, so the departure from the reference's human check is really covered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryListedDestinationIsLegal()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.StartOn("global", false, SeatKind.Human, SeatKind.Ai);
        var ground = new MovementGround(map, opening.Infrastructure);
        List<string> refused = [];
        int blockedLines = 0;
        foreach (UnitType type in new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval })
        {
            foreach (HexCell origin in map.Hexes.Keys)
            {
                (MatchState state, MatchUnit unit) = With(opening with { Units = [] }, type, origin);
                foreach (HexCell to in OneTurnMoves.Destinations(ground, type, origin, OneTurnMoves.RangeOf(type)).Where(to => to != origin))
                {
                    if (MoveRules.Check(map, state, One, new UnitMove(unit.Id, to)) is { } refusal)
                    {
                        refused.Add($"{type} {origin} to {to}: {refusal}");
                    }

                    if (type == UnitType.Armor && HexRange.Path(origin, to) is { } line && line.Zip(line.Skip(1)).Any(step => !LandMovement.CanStep(ground, step.First, step.Second)))
                    {
                        blockedLines++;
                    }
                }
            }
        }

        Assert.True(refused.Count == 0, $"{refused.Count} listed moves were refused. First: " + string.Join("; ", refused.Take(5)));
        Assert.True(blockedLines > 0, "No listed armor move has a blocked straight line, so the rule is not covered.");
    }

    /// <summary>The checks run in the reference's order and use its texts.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the owner, the map, the range, the hold and the air refusals.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each text in turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusalsUseTheReferencesTexts()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell land = MercenaryFixture.OpenHex(map, opening);
        (MatchState state, MatchUnit infantry) = With(opening, UnitType.Infantry, land);
        (state, MatchUnit air) = With(state, UnitType.Air, land);
        HexCell far = HexGrid.Disk(land, 3).First(cell => HexLines.Distance(land, cell) == 3 && map.Hexes.ContainsKey(cell));
        UnitId ghost = new(state.Seats[0].Code, UnitType.Infantry, 999);

        Assert.Equal("Unit not found: " + UnitLabels.Of(ghost), MoveRules.Check(map, state, One, new UnitMove(ghost, land)));
        Assert.Equal(MoveRules.NotYours, MoveRules.Check(map, state, new SeatId(2), new UnitMove(infantry.Id, land)));
        Assert.Equal(MoveRules.DestinationOffMap, MoveRules.Check(map, state, One, new UnitMove(infantry.Id, HexCell.Parse("83391afffffffff"))));
        Assert.Equal("infantry can move at most 1 hex(es)", MoveRules.Check(map, state, One, new UnitMove(infantry.Id, far)));
        Assert.Null(MoveRules.Check(map, state, One, new UnitMove(infantry.Id, land)));
        Assert.Null(MoveRules.Check(map, state, One, new UnitMove(air.Id, land)));
        Assert.Equal(MoveRules.CannotMove, MoveRules.Check(map, state, One, new UnitMove(air.Id, far)));
    }

    /// <summary>A ship that is told to hold on land is refused, and one that goes inland too.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the ship texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The start text for a ship on plain land and the destination text for an unreachable hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShipsAreRefusedWithTheirOwnTexts()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        var ground = new MovementGround(map, opening.Infrastructure);
        HexCell sea = map.Hexes.Values.First(hex => NavalMovement.IsOpen(ground, hex.Cell) && HexGrid.Disk(hex.Cell, 1).Any(near => map.Hexes.ContainsKey(near) && !NavalMovement.CanOccupy(ground, near))).Cell;
        HexCell inland = HexGrid.Disk(sea, 1).First(near => map.Hexes.ContainsKey(near) && !NavalMovement.CanOccupy(ground, near));
        (MatchState onLand, MatchUnit ship) = With(opening, UnitType.Naval, inland);
        (MatchState atSea, MatchUnit sailor) = With(opening, UnitType.Naval, sea);

        Assert.Equal(MoveRules.NavalStart, MoveRules.Check(map, onLand, One, new UnitMove(ship.Id, inland)));
        Assert.Equal(MoveRules.NavalDestination, MoveRules.Check(map, atSea, One, new UnitMove(sailor.Id, inland)));
        Assert.Null(MoveRules.Check(map, atSea, One, new UnitMove(sailor.Id, sea)));
    }

    /// <summary>The same move of a unit aboard is refused for a human seat and legal for an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: A human seat must unload on a landing hex first, while an AI seat's move takes the unit off its carrier, as in the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The embarked text for the human seat, and no problem for the AI seat.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMoveForAUnitAboardIsRefusedForAHumanAndLegalForAnAi()
    {
        GameMap map = CargoBoard.Map();
        MatchState state = CargoBoard.State([(1, UnitType.Naval, 1, CargoBoard.Coast), (1, UnitType.Infantry, 1, CargoBoard.Coast), (2, UnitType.Naval, 1, CargoBoard.Coast), (2, UnitType.Infantry, 1, CargoBoard.Coast)]);
        UnitId humanInfantry = CargoBoard.Id(state, 1, UnitType.Infantry, 1);
        UnitId aiInfantry = CargoBoard.Id(state, 2, UnitType.Infantry, 1);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == humanInfantry ? unit with { Carrier = CargoBoard.Id(state, 1, UnitType.Naval, 1) } : unit.Id == aiInfantry ? unit with { Carrier = CargoBoard.Id(state, 2, UnitType.Naval, 1) } : unit)] };

        Assert.Equal(MoveRules.Embarked, MoveRules.Check(map, state, new SeatId(1), new UnitMove(humanInfantry, CargoBoard.Inland)));
        Assert.Null(MoveRules.Check(map, state, new SeatId(1), new UnitMove(humanInfantry, CargoBoard.Coast)));
        Assert.Null(MoveRules.Check(map, state, new SeatId(2), new UnitMove(aiInfantry, CargoBoard.Inland)));
    }
}
