using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks the chain search of ferries and the ferry check.</summary>
/// <remarks>
/// <para>Purpose: Ports the airport chain cases of the reference on real hexes: a hop of 4, an intermediate airport, skipped illegal airports, the smaller next airport, and the reasons.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Paths with both ends, or the reference's reasons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FerryRoutesTests
{
    /// <summary>Makes a state whose only airports are the base and the given hexes, all controlled by seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Isolates the chain from the airports of the opening state.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    /// <param name="airports">The other airports.</param>
    private static MatchState Chain(OrderFixture fixture, params HexCell[] airports)
    {
        ImmutableSortedDictionary<HexCell, HexInfrastructure> infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(fixture.Base, new HexInfrastructure(0, 1, 0));
        MatchState state = fixture.State with { Infrastructure = infrastructure };
        foreach (HexCell cell in airports)
        {
            state = state with { Control = state.Control.SetItem(cell, Owner.Of(OrderFixture.One)), Infrastructure = state.Infrastructure.SetItem(cell, new HexInfrastructure(0, 1, 0)) };
        }

        return state;
    }

    /// <summary>Finds a hex at an exact measured distance from a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Builds hops of known length.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A hex of the map, other than those given, at the distance.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when none exists.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    /// <param name="from">The hex to measure from.</param>
    /// <param name="distance">The distance.</param>
    /// <param name="skip">Hexes that may not be chosen.</param>
    private static HexCell At(OrderFixture fixture, HexCell from, int distance, params HexCell[] skip) =>
        HexGrid.Disk(from, distance).Where(cell => HexLines.Distance(from, cell) == distance && fixture.Map.Hexes.ContainsKey(cell) && !skip.Contains(cell)).Order().First();

    /// <summary>A hop of 4 gives the origin and the destination.</summary>
    /// <remarks>
    /// <para>Purpose: The simplest route.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A two-hex path, and a hop of 5 with no intermediate has no chain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHopOfFourIsATwoHexPath()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell four = At(fixture, fixture.Base, 4);
        HexCell five = At(fixture, fixture.Base, 5);
        MatchState state = Chain(fixture, four, five);
        Assert.Equal([fixture.Base, four], FerryRoutes.Find(fixture.Map, state, fixture.Air, four).Path);
        FerryRoute none = FerryRoutes.Find(fixture.Map, Chain(fixture, five), fixture.Air, five);
        Assert.Equal(FerryRoutes.NoChain, none.Reason);
        Assert.Empty(none.Path);
    }

    /// <summary>A destination 8 away goes through an intermediate airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the intermediate airport case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A three-hex path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestinationEightAwayUsesTheIntermediateAirport()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell far = At(fixture, fixture.Base, 8);
        HexCell middle = HexLines.StraightPath(fixture.Base, far) is { } path ? path[4] : throw new InvalidOperationException("No straight path.");
        MatchState state = Chain(fixture, middle, far);
        Assert.Equal([fixture.Base, middle, far], FerryRoutes.Find(fixture.Map, state, fixture.Air, far).Path);
    }

    /// <summary>With two equal chains the smaller next airport is taken.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tie case, which fixes the order of the search.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The path goes through the smaller of two middle airports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EqualChainsTakeTheSmallerNextAirport()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell far = At(fixture, fixture.Base, 7);
        HexCell[] middles = [.. HexGrid.Disk(fixture.Base, 4)
            .Where(cell => cell != fixture.Base && HexLines.Distance(fixture.Base, cell) is > 0 and <= 4 && HexLines.Distance(cell, far) is > 0 and <= 4)
            .Order().Take(2)];
        Assert.Equal(2, middles.Length);
        MatchState state = Chain(fixture, [.. middles, far]);
        Assert.Equal([fixture.Base, middles[0], far], FerryRoutes.Find(fixture.Map, state, fixture.Air, far).Path);
    }

    /// <summary>A nearer illegal airport is skipped for a longer legal chain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the wrong owner, a wrecked airport and a border hex next to the origin.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The path uses only the legal middle airport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IllegalAirportsAreSkipped()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell far = At(fixture, fixture.Base, 7);
        HexCell[] middles = [.. HexGrid.Disk(fixture.Base, 4)
            .Where(cell => cell != fixture.Base && HexLines.Distance(fixture.Base, cell) is > 0 and <= 4 && HexLines.Distance(cell, far) is > 0 and <= 4)
            .Order().Take(3)];
        Assert.Equal(3, middles.Length);
        MatchState state = Chain(fixture, [middles[2], far]);
        state = state with
        {
            Control = state.Control.SetItem(middles[0], Owner.Of(new AgentWars.Core.Seats.SeatId(2))),
            Infrastructure = state.Infrastructure.SetItem(middles[0], new HexInfrastructure(0, 1, 0)).SetItem(middles[1], default),
        };
        Assert.Equal([fixture.Base, middles[2], far], FerryRoutes.Find(fixture.Map, state, fixture.Air, far).Path);
    }

    /// <summary>A missing, wrecked, foreign or current airport is refused with its reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reasons case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three texts and the already-based text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachBrokenDestinationHasItsReason()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = At(fixture, fixture.Base, 2);
        HexCell foreign = At(fixture, fixture.Base, 3);
        MatchState state = Chain(fixture) with
        {
            Control = fixture.State.Control.SetItem(foreign, Owner.Of(new AgentWars.Core.Seats.SeatId(2))).SetItem(near, Owner.Of(OrderFixture.One)),
        };
        state = state with { Infrastructure = state.Infrastructure.SetItem(foreign, new HexInfrastructure(0, 1, 0)) };
        Assert.Equal(FerryRoutes.AlreadyBased, FerryRoutes.Find(fixture.Map, state, fixture.Air, fixture.Base).Reason);
        Assert.Equal(FerryRoutes.DestinationNotIntact, FerryRoutes.Find(fixture.Map, state, fixture.Air, near).Reason);
        Assert.Equal(FerryRoutes.DestinationNotOwned, FerryRoutes.Find(fixture.Map, state, fixture.Air, foreign).Reason);
        HexCell border = fixture.Map.Hexes.Values.First(hex => hex.Role == HexRole.NeutralBorder).Cell;
        MatchState atBorder = state with { Control = state.Control.SetItem(border, Owner.Of(OrderFixture.One)), Infrastructure = state.Infrastructure.SetItem(border, new HexInfrastructure(0, 1, 0)) };
        Assert.Equal(FerryRoutes.DestinationNotIntact, FerryRoutes.Find(fixture.Map, atBorder, fixture.Air, border).Reason);
    }

    /// <summary>The ferry check gives its refusals in the order of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ferry cases of the air validation tests: the current base is refused and a neighboring airport is accepted.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One text for each broken condition, and null for a neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFerryCheckGivesItsRefusalsInOrder()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = At(fixture, fixture.Base, 2);
        MatchState state = Chain(fixture, near);
        (OrderFixture withArmor, MatchUnit armor) = (fixture with { State = state }).WithOwn(fixture.Base, UnitType.Armor, 63);
        Assert.Equal("Only air units can ferry", AirRules.Check(withArmor.Map, withArmor.State, OrderFixture.One, new FerryOrder(armor.Id, near)));
        Assert.Equal("Air unit is already based at that airport", AirRules.Check(fixture.Map, state, OrderFixture.One, new FerryOrder(fixture.Air.Id, fixture.Base)));
        Assert.Equal("Destination hex not on map", AirRules.Check(fixture.Map, state, OrderFixture.One, new FerryOrder(fixture.Air.Id, HexGrid.ResolutionZeroCells()[0])));
        Assert.Null(AirRules.Check(fixture.Map, state, OrderFixture.One, new FerryOrder(fixture.Air.Id, near)));
        MatchState noOrigin = state with { Infrastructure = state.Infrastructure.SetItem(fixture.Base, default) };
        Assert.Equal("Origin airport is not intact", AirRules.Check(fixture.Map, noOrigin, OrderFixture.One, new FerryOrder(fixture.Air.Id, near)));
    }

    /// <summary>A ferry to an unexplored hex that the seat does not control gives the same text whether or not its airport was destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: A seat cannot learn from a ferry refusal whether an airport out of sight was bombed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFerryRefusalDoesNotRevealABombedAirport()
    {
        OrderFixture fixture = OrderFixture.Start(true);
        HexCell target = fixture.Map.Hexes.Values.First(hex => hex.Infrastructure.Airports > 0 && hex.Role != HexRole.NeutralBorder && !fixture.State.Control.ContainsKey(hex.Cell)).Cell;
        var order = new FerryOrder(fixture.Air.Id, target);
        MatchState intact = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(target, new HexInfrastructure(1, 2, 1)) };
        MatchState bombed = fixture.State with { Infrastructure = fixture.State.Infrastructure.SetItem(target, default) };
        Assert.Equal(AirRules.Check(fixture.Map, intact, OrderFixture.One, order), AirRules.Check(fixture.Map, bombed, OrderFixture.One, order));
    }
}
