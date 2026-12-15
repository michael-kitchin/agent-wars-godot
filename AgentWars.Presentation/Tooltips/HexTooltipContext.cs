using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Tooltips;

/// <summary>What a hex tooltip reads, and what the viewer may see of it.</summary>
/// <remarks>
/// <para>Purpose: Every section of the tooltip needs the map, the state, the hex codes and the fog, so they travel together.</para>
/// <para>When to use: Make one for a board and reuse it. Make a new one when the view changes.</para>
/// <para>Expected outcome: An immutable value. A null viewer sees every hex, as a replay of all sides does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Map">The map.</param>
/// <param name="State">The state that <c>PlanningState</c> built from the seat's view, or the replayed state.</param>
/// <param name="Viewer">The seat that looks, or null for all sides.</param>
/// <param name="Codes">The code of each hex, from <see cref="HexCodes"/>.</param>
public sealed record HexTooltipContext(GameMap Map, MatchState State, SeatId? Viewer, FrozenDictionary<HexCell, string> Codes)
{
    /// <summary>Tells whether the viewer has explored a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Fog hides features, fortifications and weather of a hex that was never seen.</para>
    /// <para>When to use: By the sections that fog hides.</para>
    /// <para>Expected outcome: True with fog off, for all sides, or when the seat's intel holds the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool IsExplored(HexCell cell) => Fog(cell).Explored;

    /// <summary>Tells whether the viewer sees a hex now.</summary>
    /// <remarks>
    /// <para>Purpose: Ownership of a hex that nobody holds is known only where the viewer looks.</para>
    /// <para>When to use: By the control line.</para>
    /// <para>Expected outcome: True with fog off, for all sides, or when the hex is in sight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public bool IsVisible(HexCell cell) => Fog(cell).Visible;

    /// <summary>Looks up what the viewer knows of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies fog of war: with it off or no viewer, everything is known.</para>
    /// <para>When to use: By the tip builders.</para>
    /// <para>Expected outcome: Whether the hex is explored and whether it is visible now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    private (bool Explored, bool Visible) Fog(HexCell cell)
    {
        if (!State.Settings.FogOfWar || Viewer is not { } viewer)
        {
            return (true, true);
        }

        MatchSeat? seat = State.Seats.FirstOrDefault(candidate => candidate.Id == viewer);
        return seat is not null && seat.Intel.Hexes.TryGetValue(cell, out Core.Fog.HexIntel intel) ? (true, intel.IsVisible) : (false, false);
    }
}
