using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Tests that plan_route judges an air unit's destination by what the seat knows.</summary>
/// <remarks>
/// <para>Purpose: The reference read the true state for the check of the destination, so for a hex that the seat never explored the answer could be "Destination airport is not intact" although the seat only knew the airport from the map. The route tool now asks as the order check does.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: An unexplored destroyed airport gets the answer of an intact one, an explored or own destroyed one is not intact, an own intact one in reach gets its chain, and the order check gives the same reason in the first three cases.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RouteToolAirportTests
{
    private sealed record Scene(ConsultWorkspace Workspace, MatchUnit Air, SeatId Seat);

    /// <summary>Makes a fogged match from the first consultation of an export, and finds the seat's air unit.</summary>
    private static (ConsultWorkspace Base, MatchUnit Air) Open()
    {
        ConsultWorkspace baseline = ExportedWorkspace.First("europe");
        MatchUnit air = baseline.State.Units.First(unit => unit.Owner.Seat == baseline.Seat && unit.Type == UnitType.Air);
        return (baseline, air);
    }

    /// <summary>Finds a hex of the map with an airport that this seat does not hold and has not explored, away from the unit.</summary>
    private static HexCell Foreign(ConsultWorkspace workspace, MatchUnit air)
    {
        MatchSeat own = workspace.State.Seats.First(seat => seat.Id == workspace.Seat);
        return workspace.Map.Hexes.Values
            .Where(hex => hex.Infrastructure.Airports > 0 && hex.Cell != air.Cell && !own.Intel.Hexes.ContainsKey(hex.Cell) && workspace.State.Control.GetValueOrDefault(hex.Cell) != Owner.Of(workspace.Seat))
            .Select(hex => hex.Cell)
            .Order()
            .First();
    }

    private static ConsultWorkspace With(ConsultWorkspace baseline, Func<MatchState, MatchState> change) =>
        new(baseline.Map, change(baseline.State with { Settings = baseline.State.Settings with { FogOfWar = true } }), baseline.Seat);

    private static string Answer(ConsultWorkspace workspace, MatchUnit air, HexCell destination)
    {
        JsonObject answer = RouteTool.Run(JsonNode.Parse("{\"unitId\":\"" + air.Id + "\",\"destination\":\"" + workspace.View.Codes.Code(destination) + "\"}"), workspace);
        return answer["status"]?.GetValue<string>() == "error" ? answer["error"]?.GetValue<string>() ?? string.Empty : "ok";
    }

    private static string? OrderReason(ConsultWorkspace workspace, MatchUnit air, HexCell destination) =>
        AirRules.Check(workspace.Map, workspace.State, workspace.Seat, new FerryOrder(air.Id, destination));

    /// <summary>An airport that the seat never explored reads as the map has it, whether it was destroyed or not.</summary>
    /// <remarks>
    /// <para>Purpose: The seat cannot know that the airport was destroyed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The answer is that the destination is not controlled by the unit's owner, the same with the airport intact, and the order check says the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnexploredDestroyedAirportAnswersAsAnIntactOneDoes()
    {
        (ConsultWorkspace baseline, MatchUnit air) = Open();
        HexCell hex = Foreign(baseline, air);
        Owner other = Owner.Of(baseline.State.Seats.First(seat => seat.Id != baseline.Seat).Id);
        ConsultWorkspace intact = With(baseline, state => state with { Control = state.Control.SetItem(hex, other) });
        ConsultWorkspace destroyed = With(baseline, state => state with { Control = state.Control.SetItem(hex, other), Infrastructure = state.Infrastructure.SetItem(hex, default) });

        Assert.False(destroyed.View.Perspective.KnowsFortifications(hex));
        Assert.Equal(FerryRoutes.DestinationNotOwned, Answer(intact, air, hex));
        Assert.Equal(FerryRoutes.DestinationNotOwned, Answer(destroyed, air, hex));
        Assert.Equal(FerryRoutes.DestinationNotOwned, OrderReason(destroyed, air, hex));
    }

    /// <summary>An airport that the seat has explored, or holds, is judged by what it is.</summary>
    /// <remarks>
    /// <para>Purpose: The seat knows what it has seen and what it holds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A destroyed airport in an explored hex, and in a hex of the seat's own, answers that it is not intact, and the order check says the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExploredOrOwnDestroyedAirportIsNotIntact()
    {
        (ConsultWorkspace baseline, MatchUnit air) = Open();
        HexCell hex = Foreign(baseline, air);
        Owner other = Owner.Of(baseline.State.Seats.First(seat => seat.Id != baseline.Seat).Id);
        ConsultWorkspace explored = With(baseline, state => (state with { Control = state.Control.SetItem(hex, other), Infrastructure = state.Infrastructure.SetItem(hex, default) })
            .WithSeat(baseline.Seat, seat => seat with { Intel = seat.Intel with { Hexes = seat.Intel.Hexes.SetItem(hex, new HexIntel(true, 1)) } }));
        ConsultWorkspace own = With(baseline, state => state with { Control = state.Control.SetItem(hex, Owner.Of(baseline.Seat)), Infrastructure = state.Infrastructure.SetItem(hex, default) });

        Assert.True(explored.View.Perspective.KnowsFortifications(hex));
        Assert.Equal(FerryRoutes.DestinationNotIntact, Answer(explored, air, hex));
        Assert.Equal(FerryRoutes.DestinationNotIntact, Answer(own, air, hex));
        Assert.Equal(FerryRoutes.DestinationNotIntact, OrderReason(explored, air, hex));
        Assert.Equal(FerryRoutes.DestinationNotIntact, OrderReason(own, air, hex));
    }

    /// <summary>An own intact airport in reach still gets its chain.</summary>
    /// <remarks>
    /// <para>Purpose: The fix changes only what the seat cannot know.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The tool answers ok for an own intact airport that the chain reaches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOwnIntactAirportInReachGivesItsChain()
    {
        (ConsultWorkspace baseline, MatchUnit air) = Open();
        ConsultWorkspace fogged = With(baseline, state => state);
        HexCell reachable = fogged.State.Infrastructure
            .Where(pair => pair.Value.Airports > 0 && pair.Key != air.Cell && fogged.State.Control.GetValueOrDefault(pair.Key) == Owner.Of(fogged.Seat) && FerryRoutes.Find(fogged.Map, fogged.State, air, pair.Key).Reachable)
            .Select(pair => pair.Key)
            .Order()
            .First();

        Assert.Equal("ok", Answer(fogged, air, reachable));
    }
}
