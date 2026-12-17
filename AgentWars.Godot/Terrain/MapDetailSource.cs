using AgentWars.Core.Maps;
using AgentWars.Presentation.Lines;

namespace AgentWars.Godot.Terrain;

/// <summary>What <see cref="MapDetails"/> reads to draw a map's lines and names.</summary>
/// <remarks>
/// <para>Purpose: The play and replay code that shows a map knows neither the pack folder nor the loaded map, and should not. The loader puts both here, so that the layer of details can read its packs on a worker.</para>
/// <para>When to use: Set in <see cref="SceneContent.Details"/> by <see cref="MapLoader"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PackFolder">The folder of the map packs.</param>
/// <param name="Map">The loaded map.</param>
internal sealed record MapDetailSource(string PackFolder, GameMap Map)
{
    /// <summary>The lines of the whole map, read once by the caller, or null to read them here.</summary>
    /// <remarks>
    /// <para>Purpose: Reading a map's line packs can take long on the global map, so a match reads them once on a worker and each battle shares the result.</para>
    /// <para>When to use: Set for a battle.</para>
    /// <para>Expected outcome: Null for the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<GroundLineData>? SharedLines { get; init; }

    /// <summary>The area of a battle, or null for a whole map.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the lines and the city names down to what the battle's frame can show.</para>
    /// <para>When to use: Set for a battle.</para>
    /// <para>Expected outcome: Null for the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleDetail? Battle { get; init; }
}
