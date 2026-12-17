using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Everything the main thread needs to build the 3D scene of a map or a battle.</summary>
/// <remarks>
/// <para>Purpose: A worker builds it, and <see cref="MapScene"/> turns it into nodes. A strategic map and a battle differ only in this content: the ground, the images, how cells look, the cells with hints and, in the proof, the coins and route.</para>
/// <para>When to use: Produced by <see cref="MapLoader"/> and <see cref="BattleLoader"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ground">The drawn ground at the chosen relief.</param>
/// <param name="Images">The images for the shader.</param>
/// <param name="Looks">Gives the look of every cell for a selection.</param>
/// <param name="Proof">The sample coins and route of the map proof, or null for a match.</param>
/// <param name="Hints">The cells whose terrain has hints, with that terrain, and the cells whose middle keeps free of them.</param>
/// <param name="Describe">Describes a cell for the label.</param>
/// <param name="StrategicResolution">The map's strategic resolution, which picks the exaggeration.</param>
/// <param name="Battle">Whether the scene is a battle.</param>
internal sealed record SceneContent(
    DrawnGround Ground,
    TerrainImages Images,
    Func<HexCell?, ImmutableArray<CellLook>> Looks,
    ProofContent? Proof,
    HintGround Hints,
    Func<HexCell, string> Describe,
    int StrategicResolution,
    bool Battle)
{
    /// <summary>What the lines and names of a strategic map are read from, or null for a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="MapDetails"/> start reading on a worker without the caller knowing the pack folder.</para>
    /// <para>When to use: Read by <see cref="MapDetails"/>.</para>
    /// <para>Expected outcome: Null for a battle. The map proof gets one too, but only a match or a replay makes a <see cref="MapDetails"/> from it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapDetailSource? Details { get; init; }

    /// <summary>The places for urban blocks, or null for the map proof and a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Prepared on the loading worker, so a match's turns only pick from it.</para>
    /// <para>When to use: Read by <see cref="MapScene"/> when a match's board arrives.</para>
    /// <para>Expected outcome: Null where blocks never stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UrbanSpots? Urban { get; init; }
}

/// <summary>The made-up coins and route that only the map proof draws.</summary>
/// <remarks>
/// <para>Purpose: Keeps the sample board out of the content that a match shares with the proof.</para>
/// <para>When to use: Set in <see cref="SceneContent.Proof"/> by the proof's loaders.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Coins">The sample coins.</param>
/// <param name="SideColors">The side colors of the coins.</param>
/// <param name="Route">The sample route, or empty.</param>
internal sealed record ProofContent(ImmutableArray<SampleCoin> Coins, ImmutableArray<RgbColor> SideColors, ImmutableArray<HexCell> Route);
