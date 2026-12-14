using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests how the actions of an operation step change the match, ported from the reference's action tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the march, the cancel of a unit with no order, the embark and unload on a port hex, and an embark onto a ship that is somewhere else. The match is the Caribbean start with a port and a force, as in the lift launch tests.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationActionsTests
{
    /// <summary>A march action stores a march.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One success and a march order for the unit.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMarchActionStoresAMarch()
    {
        LiftArrangement arranged = LiftArrangement.Build();
        UnitId unit = arranged.State.Units.First(candidate => candidate.Type == UnitType.Infantry && candidate.Owner.Seat == arranged.Seat).Id;

        (MatchState state, int succeeded) = OperationActions.Apply(arranged.Map, arranged.State, arranged.Seat, [OperationAction.March(unit, arranged.Port)]);

        Assert.Equal(1, succeeded);
        StandingOrder order = state.StandingOrders[unit];
        Assert.Equal(StandingOrderType.March, order.Type);
        Assert.Equal(arranged.Port, order.Target);
    }

    /// <summary>Cancel of a unit with no standing order is already done.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One success.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CancelOfAUnitWithNoStandingOrderIsAlreadyDone()
    {
        LiftArrangement arranged = LiftArrangement.Build();
        UnitId unit = arranged.State.Units.First(candidate => candidate.Type == UnitType.Infantry && candidate.Owner.Seat == arranged.Seat).Id;

        (_, int succeeded) = OperationActions.Apply(arranged.Map, arranged.State, arranged.Seat, [OperationAction.Cancel(unit)]);

        Assert.Equal(1, succeeded);
    }

    /// <summary>Embark on the same coastal hex assigns the ship and unload removes it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit aboard after the embark and not after the unload.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EmbarkOnTheSameCoastalHexAssignsTheShipAndUnloadRemovesIt()
    {
        LiftArrangement arranged = LiftArrangement.Build();
        (MatchState state, UnitId infantry, UnitId ship) = OnThePort(arranged, arranged.Port);

        (MatchState loaded, int embarked) = OperationActions.Apply(arranged.Map, state, arranged.Seat, [OperationAction.Embark(infantry, ship)]);

        Assert.Equal(1, embarked);
        Assert.Equal(ship, loaded.Units.First(unit => unit.Id == infantry).Carrier);

        (MatchState unloaded, int dropped) = OperationActions.Apply(arranged.Map, loaded, arranged.Seat, [OperationAction.Unload(infantry)]);

        Assert.Equal(1, dropped);
        Assert.Null(unloaded.Units.First(unit => unit.Id == infantry).Carrier);
    }

    /// <summary>Embark on a ship at another hex fails and does not throw.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No success and no carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EmbarkOnAShipAtAnotherHexFailsAndDoesNotThrow()
    {
        LiftArrangement arranged = LiftArrangement.Build();
        (MatchState state, UnitId infantry, UnitId ship) = OnThePort(arranged, arranged.ShipHex);

        (MatchState result, int succeeded) = OperationActions.Apply(arranged.Map, state, arranged.Seat, [OperationAction.Embark(infantry, ship)]);

        Assert.Equal(0, succeeded);
        Assert.Null(result.Units.First(unit => unit.Id == infantry).Carrier);
    }

    /// <summary>Adds an infantry unit on the port and a ship on a chosen hex.</summary>
    /// <remarks>
    /// <para>Purpose: The embark cases need a ship at the port and a ship elsewhere.</para>
    /// <para>When to use: Called by the embark cases.</para>
    /// <para>Expected outcome: The state with both units, and their ids.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arranged">The arrangement.</param>
    /// <param name="shipAt">The hex the ship stands on.</param>
    private static (MatchState State, UnitId Infantry, UnitId Ship) OnThePort(LiftArrangement arranged, HexCell shipAt)
    {
        MatchSeat own = arranged.State.Seats.First(seat => seat.Id == arranged.Seat);
        MatchUnit infantry = LiftArrangement.Placed(own, UnitType.Infantry, 90, arranged.Port);
        MatchUnit ship = LiftArrangement.Placed(own, UnitType.Naval, 90, shipAt);
        return (arranged.State with { Units = arranged.State.Units.Add(infantry).Add(ship) }, infantry.Id, ship.Id);
    }
}
