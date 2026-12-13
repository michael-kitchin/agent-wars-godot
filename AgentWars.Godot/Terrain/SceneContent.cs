using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Everything the main thread needs to build the 3D scene of a map or a battle.</summary>
/// <remarks>
/// <para>Purpose: A worker builds it, and <see cref="MapScene"/> turns it into nodes. A strategic map and a battle differ only in this content: the ground, the images, how cells look, the coins, the forest cells and the route.</para>
/// <para>When to use: Produced by <see cref="MapLoader"/> and <see cref="BattleLoader"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ground">The drawn ground at the chosen relief.</param>
/// <param name="Images">The images for the shader.</param>
/// <param name="Looks">Gives the look of every cell for a selection.</param>
/// <param name="Coins">The sample coins.</param>
/// <param name="SideColors">The side colors of the coins.</param>
/// <param name="ForestCells">The forest cells that get trees.</param>
/// <param name="Route">The sample route, or empty.</param>
/// <param name="Describe">Describes a cell for the label.</param>
/// <param name="StrategicResolution">The map's strategic resolution, which picks the exaggeration.</param>
/// <param name="Battle">Whether the scene is a battle.</param>
internal sealed record SceneContent(
    DrawnGround Ground,
    TerrainImages Images,
    Func<HexCell?, ImmutableArray<CellLook>> Looks,
    ImmutableArray<SampleCoin> Coins,
    ImmutableArray<RgbColor> SideColors,
    ImmutableArray<HexCell> ForestCells,
    ImmutableArray<HexCell> Route,
    Func<HexCell, string> Describe,
    int StrategicResolution,
    bool Battle);
