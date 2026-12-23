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
internal sealed record SceneContent
{
    /// <summary>The drawn ground at the chosen relief.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the drawn ground at the chosen relief.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DrawnGround Ground { get; init; }

    /// <summary>The images for the shader.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the images for the shader.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TerrainImages Images { get; init; }

    /// <summary>Gives the look of every cell for a selection.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies gives the look of every cell for a selection.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell?, ImmutableArray<CellLook>> Looks { get; init; }

    /// <summary>The sample coins and route of the map proof, or null for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sample coins and route of the map proof, or null for a match.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ProofContent? Proof { get; init; }

    /// <summary>The cells whose terrain has hints, with that terrain, and the cells whose middle keeps free of them.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cells whose terrain has hints, with that terrain, and the cells whose middle keeps free of them.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HintGround Hints { get; init; }

    /// <summary>Describes a cell for the label.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies describes a cell for the label.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, string> Describe { get; init; }

    /// <summary>The map's strategic resolution, which picks the exaggeration.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the map's strategic resolution, which picks the exaggeration.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StrategicResolution { get; init; }

    /// <summary>Whether the scene is a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the scene is a battle.</para>
    /// <para>When to use: Set it when a <see cref="SceneContent"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Battle { get; init; }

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
