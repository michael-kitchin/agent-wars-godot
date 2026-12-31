using System.Collections.Immutable;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>Builds the view of a match for one seat.</summary>
/// <remarks>
/// <para>Purpose: The one place that decides what a seat may know. A view and a refusal both use <see cref="SeatPerspective"/>, so a refusal never says more than the view does. A knocked-out seat gets the same projection as any other seat, so it has little to see once its units and intel are gone, and its last report tells it what happened.</para>
/// <para>When to use: By the host each time it sends a seat its state.</para>
/// <para>Expected outcome: A <see cref="MatchView"/> built from the listed members only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchViewProjection
{
    /// <summary>Projects the match for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Copies each allowed value into the view and nothing else. Only the view of a human seat gets its diplomacy, so the view of an AI seat, which a scripted commander and an observer read, shows no agreement between two AIs.</para>
    /// <para>When to use: Once per seat and update.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match has no such seat.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat to project for.</param>
    /// <param name="offered">The hexes the seat is offered battles on while the offers are open, which it sees as visible and explored, as in the reference. Empty or null outside an offer.</param>
    public static MatchView For(GameMap map, MatchState state, SeatId seat, IReadOnlyCollection<HexCell>? offered = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Projecting the view of {0} for turn {1}", seat, state.TurnNumber);
        MatchSeat own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat) ?? throw new InvalidOperationException($"The match has no {seat}.");
        offered ??= [];
        SeatPerspective perspective = BattleOffers.Widen(SeatPerspective.For(map, state, seat), offered);
        Owner viewer = Owner.Of(seat);
        bool fog = state.Settings.FogOfWar;
        return new MatchView(
            seat,
            state.MapId,
            state.TurnNumber,
            state.Phase,
            state.Settings,
            [.. state.Seats.Select(candidate => new SeatSummary(candidate.Id, candidate.CountsAsHuman ? SeatKind.Human : candidate.Kind, candidate.Code, candidate.Home.Id, candidate.Nickname, candidate.Knockout, candidate.Place) { RevealedDoctrine = state.Result is null ? null : candidate.Doctrine, IsStandIn = candidate.IsStandIn })],
            state.Result,
            CityCounts(state),
            OwnData(state, own, viewer),
            [.. state.Control.Where(pair => perspective.KnowsController(pair.Key)).Select(pair => new HexControl(pair.Key, pair.Value))],
            [.. state.FortifiedCells.Where(pair => pair.Value.Count > 0 && perspective.KnowsFortifications(pair.Key)).Select(pair => new HexFortification(pair.Key, pair.Value.Count))],
            [.. perspective.Units.Where(unit => unit.Owner != viewer).Select(unit => new SeenUnit(unit.Id, unit.Owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.Origin.SubdivisionCode ?? unit.Origin.CountryCode, StepsLost = unit.StepsLost })],
            fog ? Sightings(state, own, offered) : [],
            fog ? [.. own.Intel.Units.Values] : [])
        {
            Damage = [.. state.Infrastructure.Where(pair => perspective.KnowsFortifications(pair.Key) && map.Hexes.TryGetValue(pair.Key, out StrategicHex? hex) && hex.Infrastructure != pair.Value).Select(pair => new HexDamage(pair.Key, pair.Value))],
            Diplomacy = own.CountsAsHuman ? SeatDiplomacyProjection.For(state, seat) : SeatDiplomacy.None,
            ActiveBattle = BattleViews.Summary(map, state, seat),
        };
    }

    /// <summary>Counts each seat's city hexes in a match with a turn limit, and in every match that has ended.</summary>
    /// <remarks>
    /// <para>Purpose: The counts are public in that kind of match. A match without a limit that has ended still ranks its sides by city hexes after a mutual wipe, so the result screen needs the numbers.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: One count for each seat in seat order, or null when the match has no turn limit and goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static ImmutableArray<SeatCityCount>? CityCounts(MatchState state)
    {
        if (state.Settings.Victory.TurnLimit is null && state.Phase != MatchPhase.Ended)
        {
            return null;
        }

        ImmutableDictionary<SeatId, int> counts = CityHexes.Count(state.Control, state.Infrastructure);
        return [.. state.Seats.Select(candidate => new SeatCityCount(candidate.Id, counts.GetValueOrDefault(candidate.Id)))];
    }

    /// <summary>Collects the seat's private data.</summary>
    /// <remarks>
    /// <para>Purpose: Units, orders, queues, credits, hires and the last report of the seat itself.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The seat's own values only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="viewer">The seat as an owner.</param>
    private static OwnView OwnData(MatchState state, MatchSeat own, Owner viewer) =>
        new(
            [.. state.Units.Where(unit => unit.Owner == viewer).Select(unit => new OwnUnit(unit.Id, unit.Cell, unit.DisplayOrder, unit.FormedTurn, unit.IsMercenary, unit.Carrier) { BirthCell = unit.Origin.StrategicCell, BirthPlace = CommanderTools.UnitBonusFields.BirthPlace(unit.Origin), BirthTerrain = unit.Origin.Terrain, OriginCode = unit.Origin.SubdivisionCode ?? unit.Origin.CountryCode, StepsLost = unit.StepsLost, Service = unit.Type == UnitType.Missile ? null : ServiceLookup.Of(state, unit.Id) })],
            [.. state.StandingOrders.Values.Where(order => order.Owner == viewer && state.Units.Any(unit => unit.Id == order.Unit))],
            [.. state.Production.Where(pair => state.Control.GetValueOrDefault(pair.Key) == viewer).Select(pair => new HexBuildPlan(pair.Key, pair.Value.Queue, pair.Value.StoredPoints, pair.Value.KeepBuilding))],
            own.Credits,
            own.HireOrders,
            own.LastTurn)
        {
            FoughtThisTurn = state.FoughtThisTurn.Contains(own.Id),
        };

    /// <summary>Lists the hexes a seat has seen, with its offered hexes seen now.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mergeMeleeCandidateHexesIntoHumanFogSnapshot</c> adds the offered hexes to the visible and explored hexes of the offered seat's view, so that it can see what it is asked about.</para>
    /// <para>When to use: By <see cref="For"/> with fog on.</para>
    /// <para>Expected outcome: The seat's sightings in their order, with each offered hex visible this turn, and offered hexes it had never seen added at the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="offered">The offered hexes.</param>
    private static ImmutableArray<HexSighting> Sightings(MatchState state, MatchSeat own, IReadOnlyCollection<HexCell> offered)
    {
        HashSet<HexCell> widened = [.. offered];
        return
        [
            .. own.Intel.Hexes.Select(pair => widened.Contains(pair.Key) ? new HexSighting(pair.Key, true, state.TurnNumber) : new HexSighting(pair.Key, pair.Value.IsVisible, pair.Value.LastSeenTurn)),
            .. widened.Where(cell => !own.Intel.Hexes.ContainsKey(cell)).Select(cell => new HexSighting(cell, true, state.TurnNumber)),
        ];
    }
}
