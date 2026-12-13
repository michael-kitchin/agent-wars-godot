using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks how the turn carries out ferries.</summary>
/// <remarks>
/// <para>Purpose: Ports the resolution cases of the reference's air ferry tests. The route search itself is covered by the ferry route tests.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A reachable ferry moves the unit and its cargo, an unreachable one leaves it on a base it still holds, and loses it with its cargo when the base is gone.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FerriesTests
{
    /// <summary>Finds a hex at an exact distance from a hex that is on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Airports to ferry between.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The lowest such hex.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="from">The hex to measure from.</param>
    /// <param name="distance">The distance.</param>
    private static HexCell At(OrderFixture fixture, HexCell from, int distance) =>
        HexGrid.Disk(from, distance).Where(cell => HexLines.Distance(from, cell) == distance && fixture.Map.Hexes.ContainsKey(cell)).Order().First();

    /// <summary>Gives seat 1 an airport in each of the hexes and drops every other airport.</summary>
    /// <remarks>
    /// <para>Purpose: The ferry chain of a case.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A state where the base and the given hexes are the only airports, all controlled by seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="airports">The other airports.</param>
    private static MatchState Chain(OrderFixture fixture, params HexCell[] airports)
    {
        MatchState state = fixture.State with { Infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(fixture.Base, new HexInfrastructure(0, 1, 0)) };
        foreach (HexCell cell in airports)
        {
            state = state with { Control = state.Control.SetItem(cell, Owner.Of(OrderFixture.One)), Infrastructure = state.Infrastructure.SetItem(cell, new HexInfrastructure(0, 1, 0)) };
        }

        return state with { Control = state.Control.SetItem(fixture.Base, Owner.Of(OrderFixture.One)) };
    }

    /// <summary>Carries out one ferry order on a state.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the movement step with no moves.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The ledger after the ferry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The fixture.</param>
    /// <param name="state">The state.</param>
    /// <param name="orders">The ferry orders.</param>
    private static CombatLedger Fly(OrderFixture fixture, MatchState state, params FerryOrder[] orders)
    {
        var ledger = new CombatLedger(fixture.Map, state, new ScriptedRandomSource(0.5));
        TurnMovement.Resolve(ledger, [], orders, new SeededRandomSources());
        return ledger;
    }

    /// <summary>A two-hop ferry ends on its destination and records the three airports.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit on the destination, and a path of three hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATwoHopFerryEndsOnTheDestinationAndRecordsThreeAirports()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell far = At(fixture, fixture.Base, 8);
        HexCell middle = HexLines.StraightPath(fixture.Base, far)!.Value[4];
        CombatLedger ledger = Fly(fixture, Chain(fixture, middle, far), new FerryOrder(fixture.Air.Id, far));
        Assert.Equal(far, ledger.State.Units.First(unit => unit.Id == fixture.Air.Id).Cell);
        FerryMove move = Assert.Single(ledger.Ferries);
        Assert.Equal([fixture.Base, middle, far], move.Path);
    }

    /// <summary>A hop of 4 moves, and a hop of 5 with no intermediate airport stays.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the direct hop case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The first unit arrives, and the second stays on its base without a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADirectHopOfFourMovesAndAHopOfFiveStays()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell four = At(fixture, fixture.Base, 4);
        HexCell five = At(fixture, fixture.Base, 5);
        CombatLedger moved = Fly(fixture, Chain(fixture, four), new FerryOrder(fixture.Air.Id, four));
        Assert.Equal(four, moved.State.Units.First(unit => unit.Id == fixture.Air.Id).Cell);
        Assert.Equal([fixture.Base, four], Assert.Single(moved.Ferries).Path);
        CombatLedger stayed = Fly(fixture, Chain(fixture, five), new FerryOrder(fixture.Air.Id, five));
        Assert.Equal(fixture.Base, stayed.State.Units.First(unit => unit.Id == fixture.Air.Id).Cell);
        Assert.Empty(stayed.Ferries);
        Assert.Empty(stayed.Losses);
    }

    /// <summary>An unreachable ferry keeps a legal base and loses the unit and its infantry when the base is gone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case, with the loss recorded.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air unit stays while its base is an airport that its owner controls, and then is lost with the passenger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnreachableFerryLosesTheUnitAndItsInfantryWhenTheBaseIsGone()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell five = At(fixture, fixture.Base, 5);
        (OrderFixture withInfantry, MatchUnit infantry) = fixture.WithOwn(fixture.Base, UnitType.Infantry, 72);
        MatchState state = Chain(withInfantry, five) with { Units = [.. withInfantry.State.Units.Select(unit => unit.Id == infantry.Id ? unit with { Carrier = fixture.Air.Id } : unit)] };
        FerryOrder order = new(fixture.Air.Id, five);
        Assert.Contains(fixture.Air.Id, Fly(withInfantry, state, order).State.Units.Select(unit => unit.Id));
        MatchState bombed = state with { Infrastructure = state.Infrastructure.SetItem(fixture.Base, default) };
        CombatLedger lost = Fly(withInfantry, bombed, order);
        Assert.Empty(lost.State.Units.Where(unit => unit.Id == fixture.Air.Id || unit.Id == infantry.Id));
        Assert.Equal([LossCause.FerryFailed, LossCause.CarrierLost], lost.Losses.Select(loss => loss.Cause));
        Assert.Equal([fixture.Air.Id, infantry.Id], lost.Losses.Select(loss => loss.Unit));
    }

    /// <summary>Carried infantry ends on the destination, and cargo of a unit that stays remains aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case for two owners' air units, one of them with a ferry that cannot happen.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The flown unit and its passenger stand on the destination and the passenger stays aboard. The unit that could not fly stays with its passenger.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CarriedInfantryEndsOnTheDestination()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell far = At(fixture, fixture.Base, 8);
        HexCell middle = HexLines.StraightPath(fixture.Base, far)!.Value[4];
        HexCell elsewhere = At(fixture, fixture.Base, 12);
        (OrderFixture one, MatchUnit stay) = fixture.WithOwn(fixture.Base, UnitType.Air, 72);
        (OrderFixture two, MatchUnit flyer) = one.WithOwn(fixture.Base, UnitType.Infantry, 73);
        (OrderFixture three, MatchUnit stayInfantry) = two.WithOwn(fixture.Base, UnitType.Infantry, 74);
        MatchState state = Chain(three, middle, far) with
        {
            Units = [.. three.State.Units.Select(unit => unit.Id == flyer.Id ? unit with { Carrier = fixture.Air.Id } : unit.Id == stayInfantry.Id ? unit with { Carrier = stay.Id } : unit)],
        };
        CombatLedger ledger = Fly(three, state, new FerryOrder(fixture.Air.Id, far), new FerryOrder(stay.Id, elsewhere));
        Assert.Equal(far, ledger.State.Units.First(unit => unit.Id == fixture.Air.Id).Cell);
        MatchUnit landed = ledger.State.Units.First(unit => unit.Id == flyer.Id);
        Assert.Equal(far, landed.Cell);
        Assert.Equal(fixture.Air.Id, landed.Carrier);
        Assert.Equal(fixture.Base, ledger.State.Units.First(unit => unit.Id == stay.Id).Cell);
        Assert.Equal(fixture.Base, ledger.State.Units.First(unit => unit.Id == stayInfantry.Id).Cell);
        Assert.Equal(stay.Id, ledger.State.Units.First(unit => unit.Id == stayInfantry.Id).Carrier);
    }
}
