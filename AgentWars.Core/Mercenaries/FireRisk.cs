using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Mercenaries;

/// <summary>Checks whether firing a mercenary would knock its seat out.</summary>
/// <remarks>
/// <para>Purpose: A fired mercenary becomes Neutral, and a hex that holds a Neutral unit and no fortification of the seat falls to Neutral at the end of the turn. This checks whether that would cost the seat its home or its last city hex. Unlike the reference, which counts every Neutral unit on the board, it counts only those in the seat's perspective, because a refusal that depends on a hidden unit would reveal it.</para>
/// <para>When to use: Before a dismissal.</para>
/// <para>Expected outcome: True only when the seat is safe now and would not be after the dismissal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FireRisk
{
    /// <summary>Tells whether dismissing a unit on a hex would knock the seat out.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the seat's standing with and without the hex joining the hexes that Neutral takes over.</para>
    /// <para>When to use: Before a dismissal.</para>
    /// <para>Expected outcome: True when the dismissal must be refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that dismisses.</param>
    /// <param name="hex">The hex of the unit.</param>
    public static bool WouldKnockOut(GameMap map, MatchState state, SeatId seat, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Checking whether firing on {0} would knock out {1}", hex, seat);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        HashSet<HexCell> neutral = [.. SeatPerspective.For(map, state, seat).Units.Where(unit => unit.Owner == Owner.Neutral).Select(unit => unit.Cell)];
        return !KnockedOut(map, state, own, neutral, null) && KnockedOut(map, state, own, neutral, hex);
    }

    /// <summary>Tells whether the seat would be out after the takeover.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes that the seat controls without fortifications and that hold a Neutral unit, or the extra hex, go to Neutral. The seat is out when its home is lost or it has no city hex left.</para>
    /// <para>When to use: By <see cref="WouldKnockOut"/>.</para>
    /// <para>Expected outcome: True when the seat would be out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="neutral">The hexes that hold a Neutral unit the seat can see.</param>
    /// <param name="extra">The hex of the unit being dismissed, or null.</param>
    private static bool KnockedOut(GameMap map, MatchState state, MatchSeat own, HashSet<HexCell> neutral, HexCell? extra)
    {
        Owner owner = Owner.Of(own.Id);
        Dictionary<HexCell, Owner> control = [];
        foreach ((HexCell cell, Owner holder) in state.Control)
        {
            bool takenOver = holder == owner && Fortifications.FortifiedCount(state, cell) == 0 && (neutral.Contains(cell) || extra == cell);
            control[cell] = takenOver ? Owner.Neutral : holder;
        }

        int Original(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0;
        bool homeLost = HomeLoss.Loss(own.Home.Hexes, own.Id, control, Original, map.Profile.HomeLossShare).HomeLost;
        int cityHexes = control.Count(pair => pair.Value == owner && state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells > 0);
        return homeLost || cityHexes == 0;
    }
}
