using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Gathers the facts that one step of an operation reads.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildOperationFacts</c> and the landing and port choices of <c>operationTurnFlow.ts</c>. The terrain sees the units the seat sees, where the reference's lift planners read every unit of the match.</para>
/// <para>When to use: By the turn flow before each step.</para>
/// <para>Expected outcome: Static helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationFactsBuilder
{
    /// <summary>Builds the facts for one operation of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildOperationFacts</c>.</para>
    /// <para>When to use: Before each step of each operation, with the state as it is then.</para>
    /// <para>Expected outcome: Where the seat's units are and what carries them, the stored orders, the state of the objective, and the landing and port choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="live">The match whose standing orders are read, or null for the view's own. The reference reads units and cargo from the snapshot taken when the seat began and the orders from the database as they stand.</param>
    public static OperationFacts Build(CommanderView view, Operation operation, MatchState? live = null)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(operation);
        MatchState state = view.State;
        SeatId seat = view.Seat;
        var terrain = new LiftTerrain(view);
        MatchUnit[] own = [.. view.Units.Where(unit => unit.Owner.Seat == seat)];
        HashSet<HexCell> enemyCities = [.. CampaignObjectiveFlow.KnownCitiesFor(view, ImmutableHashSet<SeatId>.Empty).Select(city => city.Cell)];
        ImmutableArray<HexCell> landings = operation.PurposeOrRaid == OperationPurpose.Campaign
            ? CampaignLiftLaunch.Landings(view, terrain, operation.Objective)
            : terrain.LandingHexes(operation.Objective);
        return new OperationFacts
        {
            TurnNumber = state.TurnNumber,
            UnitHex = own.ToDictionary(unit => unit.Id, unit => unit.Cell),
            CarrierByCargo = own.Where(unit => unit.Carrier is not null).ToDictionary(unit => unit.Id, unit => unit.Carrier!.Value),
            StoredOrders = (live ?? state).StandingOrders.Values
                .Where(order => order.Owner == Owner.Of(seat))
                .ToDictionary(order => order.Unit, order => new StoredOrderFact(order.Type, order.Type is StandingOrderType.March or StandingOrderType.Defend ? order.Target : null)),
            ObjectiveIsEnemyCity = enemyCities.Contains(operation.Objective),
            ObjectiveIsOwn = state.Control.TryGetValue(operation.Objective, out Owner holder) && holder == Owner.Of(seat),
            ObjectiveHasEnemyUnit = terrain.EnemyUnitsWithin(operation.Objective, 0) > 0,
            ChooseLanding = (from, exclude) => ChooseLandingAmong(terrain, landings, from, exclude),
            ChooseReturnPort = from => ChooseReturnPort(view, terrain, from),
            UnloadLegalAt = terrain.DebarkLegal,
        };
    }

    /// <summary>Picks the landing hex with the fewest sailing turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseLandingAmong</c>.</para>
    /// <para>When to use: When a muster is ready or a landing is repicked.</para>
    /// <para>Expected outcome: The best hex, ties to the lower hex, or null when none can be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The lift terrain.</param>
    /// <param name="hexes">The landing hexes.</param>
    /// <param name="from">Where the ships are.</param>
    /// <param name="exclude">A hex to leave out, or null.</param>
    internal static HexCell? ChooseLandingAmong(LiftTerrain terrain, IEnumerable<HexCell> hexes, HexCell from, HexCell? exclude)
    {
        (HexCell Hex, int Sail)? best = null;
        foreach (HexCell hex in hexes)
        {
            if (hex == exclude || terrain.ArrivalSailTurns(from, hex) is not { } sail)
            {
                continue;
            }

            if (best is null || sail < best.Value.Sail || (sail == best.Value.Sail && hex < best.Value.Hex))
            {
                best = (hex, sail);
            }
        }

        return best?.Hex;
    }

    /// <summary>Picks the port the ships should return to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>chooseReturnPort</c>: of the seat's held hexes that ships can enter and cargo can leave on, the six nearest by hex distance are measured by sailing turns.</para>
    /// <para>When to use: When a transit turns back.</para>
    /// <para>Expected outcome: The best port, or null when none can be reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="terrain">The lift terrain.</param>
    /// <param name="from">Where the ships are.</param>
    internal static HexCell? ChooseReturnPort(CommanderView view, LiftTerrain terrain, HexCell from)
    {
        List<(HexCell Hex, int Distance)> ports = [];
        foreach (HexCell hex in view.State.Control.Where(pair => pair.Value == Owner.Of(view.Seat)).Select(pair => pair.Key))
        {
            if (!terrain.DebarkLegal(hex) || !terrain.ShipCanEnter(hex) || HexRange.Distance(from, hex) is not { } distance)
            {
                continue;
            }

            ports.Add((hex, distance));
        }

        IEnumerable<(HexCell Hex, int Distance)> nearest = ports.OrderBy(port => port.Distance).ThenBy(port => port.Hex).Take(OperationRules.MusterCandidateLimit);
        return ChooseLandingAmong(terrain, nearest.Select(port => port.Hex), from, null);
    }
}
