using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;

namespace AgentWars.Core.State;

/// <summary>Takes features away from a tactical cell.</summary>
/// <remarks>
/// <para>Purpose: A hit turns a cell into rubble that keeps the features that were not hit, and the hex's counts follow from the cells.</para>
/// <para>When to use: By missiles, air strikes and any other loss of infrastructure.</para>
/// <para>Expected outcome: A new state. The cell is in <see cref="MatchState.Rubble"/>, and its hex's counts are recounted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InfrastructureDamage
{
    /// <summary>Destroys features of one cell.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the cell's rubble entry and recounts its hex from the cells' flags.</para>
    /// <para>When to use: Once for each cell that a hit takes features from.</para>
    /// <para>Expected outcome: A cell that already is rubble stays rubble.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="cell">The tactical cell that was hit.</param>
    /// <param name="lost">The features to take away. A flag that is off takes nothing.</param>
    public static MatchState Destroy(GameMap map, MatchState state, HexCell cell, TacticalFeatures lost)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Destroying features of {0}", cell);
        TacticalFeatures now = CellFeatures.Now(map, state, cell);
        var remaining = new TacticalFeatures(now.IsUrban && !lost.IsUrban, now.IsAirport && !lost.IsAirport, now.IsSeaport && !lost.IsSeaport);
        MatchState changed = state with { Rubble = state.Rubble.SetItem(cell, remaining) };
        HexCell hex = map.Profile.Resolutions.StrategicParentCell(cell);
        return changed with { Infrastructure = changed.Infrastructure.SetItem(hex, CellFeatures.Count(map, changed, hex)) };
    }
}
