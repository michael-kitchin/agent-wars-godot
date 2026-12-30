using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>Builds the view of a match that shows every side.</summary>
/// <remarks>
/// <para>Purpose: An observer that watches no seat in particular sees the whole board, with no fog. The result is a <see cref="MatchView"/>, so the client draws it with the code that draws a seat's view. It lists every unit as a seen unit, every controller, every fortification count and all damage, and has no sightings and an empty <see cref="OwnView"/>.</para>
/// <para>When to use: By the host, for an observer whose view is every side. Never send it to a seat, because it ignores fog.</para>
/// <para>Expected outcome: A view whose <see cref="MatchView.Seat"/> holds the first seat's ID only because the record needs one. Nothing may read it when the observer's view is every side.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when the match has no seats.</para>
/// </remarks>
public static class AllSidesView
{
    /// <summary>Projects the match with nothing hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the whole board into a view.</para>
    /// <para>When to use: Once per observer and update.</para>
    /// <para>Expected outcome: The view of every side.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the match has no seats.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    public static MatchView For(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Projecting the view of every side for turn {0}", state.TurnNumber);
        MatchSeat first = state.Seats.FirstOrDefault() ?? throw new InvalidOperationException("The match has no seats.");
        ImmutableArray<SeatCityCount>? counts = state.Settings.Victory.TurnLimit is null && state.Phase != MatchPhase.Ended
            ? null
            : [.. state.Seats.Select(seat => new SeatCityCount(seat.Id, CityHexes.Count(state.Control, state.Infrastructure).GetValueOrDefault(seat.Id)))];
        return new MatchView(
            first.Id,
            state.MapId,
            state.TurnNumber,
            state.Phase,
            state.Settings,
            [.. state.Seats.Select(seat => new SeatSummary(seat.Id, seat.CountsAsHuman ? SeatKind.Human : seat.Kind, seat.Code, seat.Home.Id, seat.Nickname, seat.Knockout, seat.Place) { RevealedDoctrine = state.Result is null ? null : seat.Doctrine, IsStandIn = seat.IsStandIn })],
            state.Result,
            counts,
            new OwnView([], [], [], 0, [], null),
            [.. state.Control.Select(pair => new HexControl(pair.Key, pair.Value))],
            [.. state.FortifiedCells.Where(pair => pair.Value.Count > 0).Select(pair => new HexFortification(pair.Key, pair.Value.Count))],
            [.. state.Units.Select(unit => new SeenUnit(unit.Id, unit.Owner, unit.Cell, unit.DisplayOrder) { OriginCode = unit.Origin.SubdivisionCode ?? unit.Origin.CountryCode, StepsLost = unit.StepsLost })],
            [],
            [])
        {
            Damage = [.. state.Infrastructure.Where(pair => map.Hexes.TryGetValue(pair.Key, out StrategicHex? hex) && hex.Infrastructure != pair.Value).Select(pair => new HexDamage(pair.Key, pair.Value))],
            ActiveBattle = state.Battle is { } battle ? new ActiveBattle(battle.Parties.Lead, battle.Parties.Opposing, battle.Hex) : null,
        };
    }
}
