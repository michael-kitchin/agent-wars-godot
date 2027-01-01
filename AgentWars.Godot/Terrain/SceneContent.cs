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
    /// <summary>The drawn ground of the map or battle at the chosen relief.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the surface and its heights, from which the terrain mesh, the picker and the camera frame are built.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; read by <see cref="MapScene"/> and <see cref="MapView"/>.</para>
    /// <para>Expected outcome: Never null; its surface lists the cells in the order that every look follows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DrawnGround Ground { get; init; }

    /// <summary>The images that the terrain shader samples.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the main thread hand ready images to the terrain without making them itself.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; read by <see cref="MapScene"/> when it builds the terrain.</para>
    /// <para>Expected outcome: Images made for <see cref="Ground"/>; never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TerrainImages Images { get; init; }

    /// <summary>A function that gives the look of every cell for a selected cell.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the scene recolor the cells when the selection changes, without knowing whether the board is a proof, a match before its first view or a battle.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; called by <see cref="MapScene"/> and <see cref="MapView"/>.</para>
    /// <para>Expected outcome: One look for each cell of the surface, in its order; the argument is the selected cell, or null for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell?, ImmutableArray<CellLook>> Looks { get; init; }

    /// <summary>The sample coins and route of the map proof, or null for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the made-up board of the proof apart from what a match draws.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker, for the map proof and a proof battle; read by <see cref="MapScene"/>, which draws the coins and route when it is set.</para>
    /// <para>Expected outcome: Null for a match and for a battle that a match plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ProofContent? Proof { get; init; }

    /// <summary>The cells whose terrain has hints, with that terrain, and the cells whose middle stays free of them.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hint layer what to scatter, and keeps the middle of a cell with a coin clear.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; read by <see cref="MapScene"/> when it builds the hints.</para>
    /// <para>Expected outcome: The free cells are the coin cells of a proof, the hinted cells of a match map, or none for a battle that a match plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HintGround Hints { get; init; }

    /// <summary>A function that describes a cell for the selection label.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the label its text without the scene knowing the map.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; called by <see cref="MapScene.Select"/> when a cell is selected.</para>
    /// <para>Expected outcome: The cell's description; an empty string for every cell of a battle that a match plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, string> Describe { get; init; }

    /// <summary>The H3 resolution of the map's strategic hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the height exaggeration, which differs between coarse and fine maps.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker from the map profile; read by <see cref="MapScene"/> for <see cref="AgentWars.Presentation.Surface.ExaggerationTable.Factor"/>.</para>
    /// <para>Expected outcome: An H3 resolution; a higher number means smaller hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StrategicResolution { get; init; }

    /// <summary>Whether the scene shows a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the height exaggeration and hides the coastline, which a battle does not draw.</para>
    /// <para>When to use: Set by <see cref="MapLoader"/> and <see cref="BattleLoader"/> on the loading worker; read by <see cref="MapScene"/>.</para>
    /// <para>Expected outcome: True for a battle, false for a strategic map or the map proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Battle { get; init; }

    /// <summary>What the lines and names of the map are read from, or null when the loader gives none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="MapDetails"/> start reading on a worker without the caller knowing the pack folder.</para>
    /// <para>When to use: Read by <see cref="MapDetails"/>.</para>
    /// <para>Expected outcome: The map loader sets one for a strategic map and the map proof, and the battle loader sets one with the battle's own detail. Only a match, a replay or a battle makes a <see cref="MapDetails"/> from it.</para>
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

    /// <summary>The merged blocks and heaps of <see cref="Urban"/>, or null where it is null.</summary>
    /// <remarks>
    /// <para>Purpose: Prepared on the loading worker, so a zoom only shows and hides groups.</para>
    /// <para>When to use: Read by <see cref="MapScene"/>. A battle has none and never merges.</para>
    /// <para>Expected outcome: Null for the map proof and a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MergedCities? Merged { get; init; }

    /// <summary>The streets of the urban cells, or empty for the map proof and while the Urban blocks and rubble effect is off at launch.</summary>
    /// <remarks>
    /// <para>Purpose: The set of urban cells never changes, so the patches are made once on the loading worker (<see cref="StreetGrid"/>).</para>
    /// <para>When to use: Read by <see cref="MapScene"/> when it builds the hints.</para>
    /// <para>Expected outcome: One patch for each urban hex of a match map, or one for a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StreetPatch> Streets { get; init; }

    /// <summary>For a battle, the level of each urban cell of the whole map, so a city's blocks stand as on the world map.</summary>
    public IReadOnlyDictionary<HexCell, HintLevel> UrbanLevels { get; init; } = System.Collections.Frozen.FrozenDictionary<HexCell, HintLevel>.Empty;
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
