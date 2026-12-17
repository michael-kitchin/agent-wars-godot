using AgentWars.Core.Terrain;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Map;

/// <summary>Made-up board content for one battle.</summary>
/// <remarks>
/// <para>Purpose: Sample content for trying a battle, which seat views replace. Ground colors come from the map's tactical cells. Cells outside the battle hex are fogged, so that the hex stands out. Six coins in two colors stand on cells of the hex. It is the same every time.</para>
/// <para>When to use: When a battle opens.</para>
/// <para>Expected outcome: Looks for the cells and six sample coins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleBoard
{
    /// <summary>The colors of the two sample sides.</summary>
    /// <remarks>
    /// <para>Purpose: Teal and orange, the first two sides of the strategic board.</para>
    /// <para>When to use: By <see cref="SideColors"/>.</para>
    /// <para>Expected outcome: Two colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<RgbColor> Colors = [RgbColor.FromHex("115E59"), RgbColor.FromHex("C2410C")];

    /// <summary>The loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the terrain of each tactical cell.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The cells of the battle hex itself.</summary>
    /// <remarks>
    /// <para>Purpose: Everything else is fogged.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: The core cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableHashSet<HexCell> _core;

    /// <summary>Makes the board of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the six coins.</para>
    /// <para>When to use: When a battle opens.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="hex">The strategic hex of the battle.</param>
    public BattleBoard(GameMap map, HexCell hex)
    {
        _map = map;
        ImmutableArray<HexCell> core = BattleArea.Core(hex, map.Profile.Resolutions.Tactical).Sort((a, b) => string.CompareOrdinal(a.ToString(), b.ToString()));
        _core = [.. core];
        Coins = [.. Enumerable.Range(0, 6).Select(index => new SampleCoin(core[(index * core.Length / 6) + (core.Length / 12)], 1, index % 2, SampleCoin.TypeAt(index)))];
    }

    /// <summary>The six sample coins.</summary>
    /// <remarks>
    /// <para>Purpose: Two colors on cells spread over the hex.</para>
    /// <para>When to use: By the coin layer.</para>
    /// <para>Expected outcome: Six coins, alternating between the two colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SampleCoin> Coins { get; }

    /// <summary>The colors of the two sides.</summary>
    /// <remarks>
    /// <para>Purpose: Colors the coins.</para>
    /// <para>When to use: By the coin layer.</para>
    /// <para>Expected outcome: Two colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<RgbColor> SideColors => Colors;

    /// <summary>Gives the look of each cell of the battle surface.</summary>
    /// <remarks>
    /// <para>Purpose: Ground from the tactical terrain, fog outside the hex, and the selection.</para>
    /// <para>When to use: When the battle loads, and for the flags when the selection changes.</para>
    /// <para>Expected outcome: One look for each cell, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The surface's cells.</param>
    /// <param name="selected">The selected cell, or null.</param>
    public ImmutableArray<CellLook> Looks(ImmutableArray<HexCell> cells, HexCell? selected) =>
        [.. cells.Select(cell => new CellLook(
            _map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) ? TerrainPalette.ColorOf(tactical.Terrain) : TerrainPalette.OffMap,
            default,
            false,
            _core.Contains(cell),
            selected == cell,
            Terrain: _map.TacticalCells.TryGetValue(cell, out TacticalCell material) ? material.Terrain : null))];
}
