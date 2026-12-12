using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests who controls what when a match starts.</summary>
/// <remarks>
/// <para>Purpose: Covers the occupation rule, the air rule, the home rule and the shared hex rule.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningControlTests
{
    /// <summary>Three hexes that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: Valid resolution 3 cells.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Three hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell[] Cells = [HexCell.Parse("83391afffffffff"), .. HexGrid.Disk(HexCell.Parse("83391afffffffff"), 1).Where(cell => cell != HexCell.Parse("83391afffffffff")).Take(2)];

    /// <summary>Makes a seat with a home.</summary>
    /// <remarks>
    /// <para>Purpose: A seat of the given number and kind with the given hexes.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchSeat Seat(int number, params HexCell[] home) =>
        new(new SeatId(number), SeatKind.Ai, new SideCode(SeatKind.Ai, number), new HomeRegion($"home{number}", $"Home {number}", [.. home.Order()]), null);

    /// <summary>Makes a unit of a seat on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with a plain origin.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchUnit Unit(MatchSeat seat, UnitType type, HexCell cell, int ordinal = 1) =>
        new(new UnitId(seat.Code, type, ordinal), Owner.Of(seat.Id), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>A hex whose ground and sea units are one seat's goes to that seat.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the occupation rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Control of the occupied hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexOccupiedByOneSeatGoesToThatSeat()
    {
        MatchSeat one = Seat(1, Cells[0]);
        MatchSeat two = Seat(2, Cells[1]);

        var control = OpeningControl.Build([one, two], [Unit(one, UnitType.Infantry, Cells[2]), Unit(one, UnitType.Armor, Cells[2], 2)]);

        Assert.Equal(Owner.Of(one.Id), control[Cells[2]]);
    }

    /// <summary>A hex with units of two seats, or with air only, goes to nobody.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the mixed and air rules.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMixedOrAirOnlyHexGoesToNobody()
    {
        MatchSeat one = Seat(1, Cells[0]);
        MatchSeat two = Seat(2, Cells[1]);

        var control = OpeningControl.Build([one, two], [Unit(one, UnitType.Infantry, Cells[2]), Unit(two, UnitType.Naval, Cells[2]), Unit(one, UnitType.Air, Cells[2], 3)]);

        Assert.False(control.ContainsKey(Cells[2]));
        Assert.False(OpeningControl.Build([one], [Unit(one, UnitType.Air, Cells[2])]).ContainsKey(Cells[2]));
    }

    /// <summary>A hex in exactly one home goes to its seat even when another seat's units stand there, and a hex in two homes keeps the first answer.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the home rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The home's seat, and the occupier of the shared hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExactlyOneHomeReplacesTheOccupationAndTwoHomesDoNot()
    {
        MatchSeat one = Seat(1, Cells[0], Cells[2]);
        MatchSeat two = Seat(2, Cells[1], Cells[2]);

        var control = OpeningControl.Build([one, two], [Unit(two, UnitType.Infantry, Cells[0]), Unit(two, UnitType.Infantry, Cells[2], 2)]);

        Assert.Equal(Owner.Of(one.Id), control[Cells[0]]);
        Assert.Equal(Owner.Of(two.Id), control[Cells[1]]);
        Assert.Equal(Owner.Of(two.Id), control[Cells[2]]);
    }
}
