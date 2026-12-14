using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>What a seat could build next.</summary>
/// <remarks>
/// <para>Purpose: Tells the prompt whether to teach ships and missiles before the seat has any.</para>
/// <para>When to use: Built once for each consultation.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CanBuildNaval">Whether a controlled city can build a ship and the seat is under its ship cap</param>
/// <param name="CanBuildMissile">Whether a controlled city can build a missile and the seat is under its missile cap</param>
public sealed record SeatBuildCapabilities(bool CanBuildNaval, bool CanBuildMissile)
{
    /// <summary>Reads the capabilities of a seat from the match.</summary>
    /// <remarks>
    /// <para>Purpose: Looks at each hex the seat controls and the cap of each type.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: The capabilities.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat to read</param>
    public static SeatBuildCapabilities Of(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading what {0} could build", seat);
        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        int ships = state.Units.Count(unit => !unit.IsMercenary && unit.Owner.Seat == seat && unit.Type == UnitType.Naval);
        int missiles = state.Units.Count(unit => !unit.IsMercenary && unit.Owner.Seat == seat && unit.Type == UnitType.Missile);
        bool navalOpen = ships < caps.For(UnitType.Naval);
        bool missileOpen = missiles < caps.For(UnitType.Missile);
        bool canNaval = false;
        bool canMissile = false;
        foreach ((HexCell cell, Owner owner) in state.Control)
        {
            if (owner.Seat != seat || map.Hexes.GetValueOrDefault(cell) is not { } hex || hex.Role == HexRole.NeutralBorder)
            {
                continue;
            }

            var available = BuildRules.ItemsFor(map.Profile.Rules, state.Infrastructure.GetValueOrDefault(cell), hex.HasSeaAccess, 0);
            canNaval |= navalOpen && available.Contains(QueueItem.Naval);
            canMissile |= missileOpen && available.Contains(QueueItem.Missile);
        }

        return new SeatBuildCapabilities(canNaval, canMissile);
    }
}
