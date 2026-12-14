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
    /// <summary>The side that owns the made-up units.</summary>
    /// <remarks>
    /// <para>Purpose: Unit ids need a side.</para>
    /// <para>When to use: Used by <see cref="Unit"/>, <see cref="Ship"/> and <see cref="Plane"/>.</para>
    /// <para>Expected outcome: The first AI side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SideCode Side = new(SeatKind.Ai, 1);

    /// <summary>A hex that the cases place everything on.</summary>
    /// <remarks>
    /// <para>Purpose: The force rules do not depend on where units stand.</para>
    /// <para>When to use: Used for every unit and operation hex.</para>
    /// <para>Expected outcome: One fixed hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Anywhere = HexCell.Parse("831fa5fffffffff");

    /// <summary>Makes an infantry id.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: Called when a case names a ground unit.</para>
    /// <para>Expected outcome: The infantry of the side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The unit's number.</param>
    private static UnitId Unit(int number) => new(Side, UnitType.Infantry, number);

    /// <summary>Makes a ship id.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: Called when a case names a carrier ship.</para>
    /// <para>Expected outcome: The naval unit of the side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The ship's number.</param>
    private static UnitId Ship(int number) => new(Side, UnitType.Naval, number);

    /// <summary>Makes an aircraft id.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: Called when a case names an air carrier.</para>
    /// <para>Expected outcome: The air unit of the side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The aircraft's number.</param>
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

    /// <summary>Makes a match unit of the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup reads a unit's carrier, so it needs a whole unit.</para>
    /// <para>When to use: Called by the lookup case, which sets the carrier with a <c>with</c> expression.</para>
    /// <para>Expected outcome: A unit of seat 1 on the common hex with no carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit's id.</param>
    private static MatchUnit Placed(UnitId id) => new(id, Owner.Of(new SeatId(1)), Anywhere, new UnitOrigin(Anywhere, null, TerrainKind.Plains, false), 1);

    /// <summary>Makes an operation in its muster phase.</summary>
    /// <remarks>
    /// <para>Purpose: The force rules read the units and carriers of an operation and nothing else.</para>
    /// <para>When to use: Called to build the operations of each case.</para>
    /// <para>Expected outcome: An engine operation launched on turn 1 with the given units and carriers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The operation's id.</param>
    /// <param name="method">Sea or air.</param>
    /// <param name="units">The ground units.</param>
    /// <param name="carriers">The carriers.</param>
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
