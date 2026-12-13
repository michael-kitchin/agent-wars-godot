using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests which units operations hold and which operation carries a unit, ported from the reference's force tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the force ids, the match of a unit with its carrier and the lookup through the match.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationForceTests
{
    private static readonly SideCode Side = new(SeatKind.Ai, 1);

    private static readonly HexCell Anywhere = HexCell.Parse("831fa5fffffffff");

    private static UnitId Unit(int number) => new(Side, UnitType.Infantry, number);

    private static UnitId Ship(int number) => new(Side, UnitType.Naval, number);

    private static UnitId Plane(int number) => new(Side, UnitType.Air, number);

    /// <summary>Force ids collect the ground units and carriers of sea and air operations.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the force id case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The five ids, and an empty set for no operation.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ForceIdsCollectGroundUnitsAndCarriersFromSeaAndAirOperations()
    {
        Operation[] operations = [Make("sea-1", OperationMethod.Sea, [Unit(1), Unit(2)], [Ship(1)]), Make("air-1", OperationMethod.Air, [Unit(3)], [Plane(1)])];

        Assert.Equal(new HashSet<UnitId> { Unit(1), Unit(2), Unit(3), Ship(1), Plane(1) }, OperationForce.ForceIds(operations));
        Assert.Empty(OperationForce.ForceIds([]));
    }

    /// <summary>The carrying operation matches the unit and its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the carrying case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A record for the matching pair, and null for any other pair or no carrier.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheCarryingOperationMatchesTheUnitAndItsCarrier()
    {
        Operation[] operations = [Make("sea-1", OperationMethod.Sea, [Unit(1), Unit(2)], [Ship(1)]), Make("air-1", OperationMethod.Air, [Unit(3)], [Plane(1)])];

        Assert.Equal(new OperationCargo("sea-1", OperationMethod.Sea, Ship(1)), OperationForce.CarryingUnit(operations, Unit(1), Ship(1)));
        Assert.Equal(new OperationCargo("air-1", OperationMethod.Air, Plane(1)), OperationForce.CarryingUnit(operations, Unit(3), Plane(1)));
        Assert.Null(OperationForce.CarryingUnit(operations, Unit(1), Ship(2)));
        Assert.Null(OperationForce.CarryingUnit(operations, Unit(9), Ship(1)));
        Assert.Null(OperationForce.CarryingUnit(operations, Unit(1), null));
    }

    /// <summary>The lookup reads the carrier of a unit from the match.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the lookup case. A unit aboard a ship of the operation is found, a unit of the operation that is not aboard is not, and a unit aboard an aircraft is not a naval cargo.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A record for the first unit only.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheLookupReadsTheCarrierOfAUnitFromTheMatch()
    {
        Operation[] operations = [Make("sea-1", OperationMethod.Sea, [Unit(1), Unit(2), Unit(5)], [Ship(1)])];

        Assert.Equal(new OperationCargo("sea-1", OperationMethod.Sea, Ship(1)), OperationForce.CargoOf(operations, Placed(Unit(1)) with { Carrier = Ship(1) }));
        Assert.Null(OperationForce.CargoOf(operations, Placed(Unit(2))));
        Assert.Null(OperationForce.CargoOf(operations, Placed(Unit(5)) with { Carrier = Plane(1) }));
    }

    private static MatchUnit Placed(UnitId id) => new(id, Owner.Of(new SeatId(1)), Anywhere, new UnitOrigin(Anywhere, null, TerrainKind.Plains, false), 1);

    private static Operation Make(string id, OperationMethod method, ImmutableArray<UnitId> units, ImmutableArray<UnitId> carriers) => new()
    {
        Id = id,
        Method = method,
        Objective = Anywhere,
        Muster = Anywhere,
        Units = units,
        Carriers = carriers,
        Phase = OperationPhase.Muster,
        Source = OperationSource.Engine,
        LaunchedTurn = 1,
        PhaseTurn = 1,
    };
}
