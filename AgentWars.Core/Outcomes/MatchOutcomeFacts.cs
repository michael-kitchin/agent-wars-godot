using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>Builds the end of turn facts from a match.</summary>
/// <remarks>
/// <para>Purpose: City hexes and intact home cells come from the state's current infrastructure. Home loss and the cells that each seat holds of a home come from the map's original urban counts and the map's share.</para>
/// <para>When to use: By <c>TurnLifecycle.FinishTurn</c>.</para>
/// <para>Expected outcome: The facts of the active seats in seat order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchOutcomeFacts
{
    /// <summary>Builds the facts.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for each active seat in seat order.</para>
    /// <para>When to use: At the end of each turn.</para>
    /// <para>Expected outcome: The facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="map">The map the match is played on.</param>
    public static EndOfTurnFacts Build(MatchState state, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Building the end of turn facts of turn {0}", state.TurnNumber);
        ImmutableArray<MatchSeat> active = [.. state.Seats.Where(seat => seat.IsActive)];
        ImmutableDictionary<SeatId, int> cityHexes = CityHexes.Count(state.Control, state.Infrastructure);
        double share = map.Profile.HomeLossShare;
        int Original(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0;

        return new EndOfTurnFacts(
            state.TurnNumber,
            state.Settings.Victory,
            [
                .. active.Select(seat => new SeatFacts(
                    seat.Id,
                    HomeLoss.Loss(seat.Home.Hexes, seat.Id, state.Control, Original, share).HomeLost,
                    cityHexes.GetValueOrDefault(seat.Id),
                    seat.Home.Hexes.Sum(cell => state.Infrastructure.TryGetValue(cell, out HexInfrastructure now) ? now.UrbanCells : 0),
                    active.Where(other => other.Id != seat.Id).ToImmutableDictionary(
                        other => other.Id, other => HomeLoss.Control(seat.Home.Hexes, other.Id, state.Control, Original, share).HeldUrbanCells))),
            ]);
    }
}
