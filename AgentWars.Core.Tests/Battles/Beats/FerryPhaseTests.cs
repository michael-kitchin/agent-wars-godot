using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the ferry phase of a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the six reference cases that call <c>applyTacticalFerryPhaseOnBattle</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FerryPhaseTests
{
    /// <summary>Builds a battle with one air unit on an origin cell and a destination one step away.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The context, the air unit, the origin and the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (BattleContext Context, SubUnit Air, HexCell Origin, HexCell Dest) Scene(bool originAirport, bool destAirport, bool originRubble = false, bool destRubble = false, params UnitType[] cargo)
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell dest = FireFixtures.Ring(world, origin, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, origin);
        IEnumerable<SubUnit> aboard = cargo.Select((type, index) => BattleWorld.Sub(world.Human, type, 21 + index, origin, air.Id));
        BattleContext context = world.With([air, .. aboard]);
        ImmutableSortedSet<HexCell>.Builder airports = ImmutableSortedSet.CreateBuilder<HexCell>();
        ImmutableSortedSet<HexCell>.Builder rubble = ImmutableSortedSet.CreateBuilder<HexCell>();
        if (originAirport)
        {
            airports.Add(origin);
        }

        if (destAirport)
        {
            airports.Add(dest);
        }

        if (originRubble)
        {
            rubble.Add(origin);
        }

        if (destRubble)
        {
            rubble.Add(dest);
        }

        return (context with { Battle = context.Battle with { Airports = airports.ToImmutable(), Rubble = rubble.ToImmutable() } }, air, origin, dest);
    }

    /// <summary>Keeps air in place when the destination has no airport.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's no-airport case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unit stays and nothing is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirDoesNotMoveToACellWithoutAnAirport()
    {
        (BattleContext context, SubUnit air, HexCell origin, HexCell dest) = Scene(true, false);

        FerryResult result = FerryPhase.Apply(context, [new BeatFerry(air.Id, dest)], context.Battle.Parties.Lead);

        Assert.Equal(origin, result.Battle.SubUnits[0].Cell);
        Assert.Empty(result.Removed);
    }

    /// <summary>Keeps air in place when the destination is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's rubble case: an airport flag does not help a cell that is rubble.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unit stays and nothing is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirDoesNotMoveOntoARubbleCellEvenIfItWasAnAirport()
    {
        (BattleContext context, SubUnit air, HexCell origin, HexCell dest) = Scene(true, true, destRubble: true);

        FerryResult result = FerryPhase.Apply(context, [new BeatFerry(air.Id, dest)], context.Battle.Parties.Lead);

        Assert.Equal(origin, result.Battle.SubUnits[0].Cell);
        Assert.Empty(result.Removed);
    }

    /// <summary>Lets air escape a ruined origin.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's escape case: an intact destination is enough.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unit lands on the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirStillFerriesWhenTheDestinationIsIntactAndTheOriginIsRubble()
    {
        (BattleContext context, SubUnit air, _, HexCell dest) = Scene(true, true, originRubble: true);

        FerryResult result = FerryPhase.Apply(context, [new BeatFerry(air.Id, dest)], context.Battle.Parties.Lead);

        Assert.Equal(dest, result.Battle.SubUnits[0].Cell);
        Assert.Empty(result.Removed);
    }

    /// <summary>Destroys air that cannot land and cannot stay.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's abort case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unit is gone and listed as removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirIsDestroyedWhenTheDestinationIsIllegalAndTheOriginAirportIsGone()
    {
        (BattleContext context, SubUnit air, _, HexCell dest) = Scene(true, false, originRubble: true);

        FerryResult result = FerryPhase.Apply(context, [new BeatFerry(air.Id, dest)], context.Battle.Parties.Lead);

        Assert.Empty(result.Battle.SubUnits);
        Assert.Equal([air.Id], result.Removed.Select(unit => unit.Id));
    }

    /// <summary>Takes infantry along on a ferry and loses it with a lost air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cargo case, both halves.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cargo lands with the carrier, or is removed with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmbarkedInfantryMovesWithTheAirUnitAndIsDestroyedWithALostOrigin()
    {
        (BattleContext moving, SubUnit air, _, HexCell dest) = Scene(true, true, cargo: UnitType.Infantry);
        FerryResult arrived = FerryPhase.Apply(moving, [new BeatFerry(air.Id, dest)], moving.Battle.Parties.Lead);
        SubUnit infantry = arrived.Battle.SubUnits.First(unit => unit.Type == UnitType.Infantry);

        (BattleContext doomed, SubUnit lostAir, _, HexCell lostDest) = Scene(true, false, originRubble: true, cargo: UnitType.Infantry);
        FerryResult destroyed = FerryPhase.Apply(doomed, [new BeatFerry(lostAir.Id, lostDest)], doomed.Battle.Parties.Lead);

        Assert.Equal(dest, infantry.Cell);
        Assert.Equal(air.Id, infantry.EmbarkedOn);
        Assert.Empty(arrived.Removed);
        Assert.Empty(destroyed.Battle.SubUnits);
        Assert.Equal(2, destroyed.Removed.Length);
        Assert.Contains(destroyed.Removed, unit => unit.Id == lostAir.Id);
        Assert.Contains(destroyed.Removed, unit => unit.Type == UnitType.Infantry);
    }

    /// <summary>Ferries air to an intact airport cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's happy path.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The unit lands on the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirFerriesToAnIntactAirportCellInTheFootprint()
    {
        (BattleContext context, SubUnit air, _, HexCell dest) = Scene(true, true);

        FerryResult result = FerryPhase.Apply(context, [new BeatFerry(air.Id, dest)], context.Battle.Parties.Lead);

        Assert.Equal(dest, result.Battle.SubUnits[0].Cell);
    }

    /// <summary>Leaves a battle alone when there are no ferry orders.</summary>
    /// <remarks>
    /// <para>Purpose: The early return of the reference.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The same battle and state come back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOrdersChangeNothing()
    {
        (BattleContext context, _, _, _) = Scene(true, true);

        FerryResult result = FerryPhase.Apply(context, [], context.Battle.Parties.Lead);

        Assert.Same(context.Battle, result.Battle);
        Assert.Same(context.State, result.State);
    }
}
