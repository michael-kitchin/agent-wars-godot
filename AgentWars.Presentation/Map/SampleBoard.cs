using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Map;

/// <summary>Made-up board content for trying the map.</summary>
/// <remarks>
/// <para>Purpose: This is sample content for trying the map, and seat views replace it. It is the same every time and uses no random numbers. Territory is the hexes of the first four home regions, one color each: #115E59, #C2410C, #2563EB and #9D174D, with fewer sides when the map has fewer homes. Other land has no side. Fog covers every hex more than three steps from a hex of the first side.</para>
/// <para>When to use: Until real views drive the map.</para>
/// <para>Expected outcome: Two calls for the same map give equal boards.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleBoard
{
    /// <summary>The fog range in steps from the first side.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes within this many steps of the first side stay clear.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ClearSteps = 3;

    /// <summary>The strength of a side's tint.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the terrain show through.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: 0.32.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double TintStrength = 0.32;

    /// <summary>The side colors in order.</summary>
    /// <remarks>
    /// <para>Purpose: Teal, orange, blue and plum, close to the mockups.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Four colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<RgbColor> Palette =
        [RgbColor.FromHex("115E59"), RgbColor.FromHex("C2410C"), RgbColor.FromHex("2563EB"), RgbColor.FromHex("9D174D")];

    /// <summary>Creates a board from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Used by <see cref="Create"/>.</para>
    /// <para>When to use: Not directly.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="sides">The side index of each territory hex.</param>
    /// <param name="fogged">The hexes under fog.</param>
    private SampleBoard(GameMap map, ImmutableDictionary<HexCell, int> sides, ImmutableHashSet<HexCell> fogged)
    {
        Map = map;
        Sides = sides;
        Fogged = fogged;
    }

    /// <summary>The map that the board is for.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the terrain of each hex.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: The map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; }

    /// <summary>The side that holds each territory hex, as an index into <see cref="SideColors"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Each hex is in at most one side.</para>
    /// <para>When to use: By <see cref="Looks"/> and tests.</para>
    /// <para>Expected outcome: Only hexes of the first four home regions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<HexCell, int> Sides { get; }

    /// <summary>The hexes under fog.</summary>
    /// <remarks>
    /// <para>Purpose: Everything more than three steps from the first side.</para>
    /// <para>When to use: By <see cref="Looks"/> and tests.</para>
    /// <para>Expected outcome: Empty when the map has no homes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<HexCell> Fogged { get; }

    /// <summary>The side colors.</summary>
    /// <remarks>
    /// <para>Purpose: The colors of the sides that exist.</para>
    /// <para>When to use: By <see cref="Looks"/>.</para>
    /// <para>Expected outcome: One color for each side, at most four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RgbColor> SideColors => [.. Palette.Take(Math.Min(Map.Homes.Length, Palette.Length))];

    /// <summary>Makes the sample board of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment.</para>
    /// <para>When to use: After a map loads.</para>
    /// <para>Expected outcome: The same board each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    public static SampleBoard Create(GameMap map)
    {
        ImmutableDictionary<HexCell, int>.Builder sides = ImmutableDictionary.CreateBuilder<HexCell, int>();
        for (int side = 0; side < Math.Min(map.Homes.Length, Palette.Length); side++)
        {
            foreach (HexCell cell in map.Homes[side].Hexes)
            {
                sides.TryAdd(cell, side);
            }
        }

        ImmutableHashSet<HexCell> fogged = [];
        if (map.Homes.Length > 0)
        {
            HashSet<HexCell> clear = [];
            foreach (HexCell origin in map.Homes[0].Hexes)
            {
                clear.UnionWith(HexGrid.Disk(origin, ClearSteps));
            }

            fogged = [.. map.Hexes.Keys.Where(cell => !clear.Contains(cell))];
        }

        return new SampleBoard(map, sides.ToImmutable(), fogged);
    }

    /// <summary>Gives the look of each cell of a surface.</summary>
    /// <remarks>
    /// <para>Purpose: Ground from the terrain, the side's tint, fog and selection.</para>
    /// <para>When to use: When a map loads, and again for the flags when the selection changes.</para>
    /// <para>Expected outcome: One look for each cell, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The surface's cells.</param>
    /// <param name="selected">The selected cell, or null.</param>
    public ImmutableArray<CellLook> Looks(ImmutableArray<HexCell> cells, HexCell? selected)
    {
        ImmutableArray<RgbColor> colors = SideColors;
        return [.. cells.Select(cell =>
        {
            RgbColor ground = Map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? TerrainPalette.ColorOf(hex.Terrain) : TerrainPalette.OffMap;
            bool held = Sides.TryGetValue(cell, out int side) && side < colors.Length;
            return new CellLook(ground, held ? colors[side] : default, held ? TintStrength : 0.0, Fogged.Contains(cell), selected == cell);
        })];
    }
}
