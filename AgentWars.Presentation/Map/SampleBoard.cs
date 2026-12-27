using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Map;

/// <summary>A sample coin or stack of coins on a hex.</summary>
/// <remarks>
/// <para>Purpose: Made-up token content for trying the map.</para>
/// <para>When to use: In <see cref="SampleBoard.Coins"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex that holds the coin.</param>
/// <param name="Count">The number of coins, 1 for a single coin and 3 for a stack.</param>
/// <param name="Side">The side index whose color the coin takes.</param>
/// <param name="Type">The type of unit whose symbol the coin shows.</param>
public readonly record struct SampleCoin(HexCell Cell, int Count, int Side, UnitType Type)
{
    /// <summary>The types that sample coins show, in turn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the proof show every kind of symbol that the match's coins have.</para>
    /// <para>When to use: By the boards that make sample coins.</para>
    /// <para>Expected outcome: Infantry, armor, air and missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<UnitType> Types { get; } = [UnitType.Infantry, UnitType.Armor, UnitType.Air, UnitType.Missile];

    /// <summary>Gives the type of the sample coin at a place in a list.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule for the map proof and for battles.</para>
    /// <para>When to use: When a board makes its coins.</para>
    /// <para>Expected outcome: The types in turn, wrapping around.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The coin's place in its board's list.</param>
    public static UnitType TypeAt(int index) => Types[index % Types.Length];
}

/// <summary>Made-up board content for trying the map.</summary>
/// <remarks>
/// <para>Purpose: This is sample content for trying the map, and seat views replace it. It is the same every time and uses no random numbers. Territory is the hexes of the first four home regions, one color each: #115E59, #C2410C, #2563EB and #9D174D, with fewer sides when the map has fewer homes. Other land has no side. Every hex more than three steps from a hex of the first side is unexplored, unless <see cref="Explored"/> clears them.</para>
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
    /// <param name="unexplored">The hexes that count as unexplored.</param>
    /// <param name="coins">The sample coins.</param>
    /// <param name="route">The sample route.</param>
    private SampleBoard(GameMap map, ImmutableDictionary<HexCell, int> sides, ImmutableHashSet<HexCell> unexplored, ImmutableArray<SampleCoin> coins, ImmutableArray<HexCell> route)
    {
        Map = map;
        Sides = sides;
        Unexplored = unexplored;
        Coins = coins;
        Route = route;
    }

    /// <summary>The sample coins.</summary>
    /// <remarks>
    /// <para>Purpose: One coin on a flat hex and one on a steep one, a stack of three on a flat hex beside the first and one on a steep hex beside the first, and one on the first hex of each side's territory. The flat and steep hexes are the test hexes of the map, when it has them.</para>
    /// <para>When to use: By the coin layer and the visibility tests.</para>
    /// <para>Expected outcome: The same coins each time, on distinct hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SampleCoin> Coins { get; }

    /// <summary>The sample route as a list of hexes.</summary>
    /// <remarks>
    /// <para>Purpose: On the global map it is the path from near Japan to near California, which crosses 180 degrees. On Western Europe it crosses the Alps. Other maps get the path between their first two home regions.</para>
    /// <para>When to use: By the route layer.</para>
    /// <para>Expected outcome: At least two hexes, or empty when no path exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Route { get; }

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

    /// <summary>The hexes that count as unexplored.</summary>
    /// <remarks>
    /// <para>Purpose: Everything more than three steps from the first side.</para>
    /// <para>When to use: By <see cref="Looks"/> and tests.</para>
    /// <para>Expected outcome: Empty when the map has no homes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<HexCell> Unexplored { get; }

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

        ImmutableHashSet<HexCell> unexplored = [];
        if (map.Homes.Length > 0)
        {
            HashSet<HexCell> clear = [];
            foreach (HexCell origin in map.Homes[0].Hexes)
            {
                clear.UnionWith(HexGrid.Disk(origin, ClearSteps));
            }

            unexplored = [.. map.Hexes.Keys.Where(cell => !clear.Contains(cell))];
        }

        return new SampleBoard(map, sides.ToImmutable(), unexplored, CoinsFor(map), RouteFor(map));
    }

    /// <summary>Gives the same board with every hex explored.</summary>
    /// <remarks>
    /// <para>Purpose: The weather pictures of the map proof show the full effect, which an unexplored hex's dots and thinner snow would hide.</para>
    /// <para>When to use: When the proof paints sample weather.</para>
    /// <para>Expected outcome: A board with the same sides, coins and route and no unexplored hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SampleBoard Explored() => new(Map, Sides, [], Coins, Route);

    /// <summary>Gives the steep and flat test hexes of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Western Europe has the Alps (831f9dfffffffff) and the Netherlands (831969fffffffff), and the global map has the Himalaya (813c3ffffffffff) and the Congo (816abffffffffff). Any other map uses its first mountain hex and its first plains hex.</para>
    /// <para>When to use: By <see cref="CoinsFor"/>, and for the steep and flat places that a measurement looks at.</para>
    /// <para>Expected outcome: Two hexes that are on the map. A map with no mountains or no plains gives its first or last hex instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static (HexCell Steep, HexCell Flat) TestHexes(GameMap map)
    {
        HexCell steep = HexCell.Parse(map.Profile.Resolutions.Strategic == 3 ? "831f9dfffffffff" : "813c3ffffffffff");
        HexCell flat = HexCell.Parse(map.Profile.Resolutions.Strategic == 3 ? "831969fffffffff" : "816abffffffffff");
        if (map.Hexes.ContainsKey(steep) && map.Hexes.ContainsKey(flat))
        {
            return (steep, flat);
        }

        StrategicHex? mountain = map.Hexes.Values.FirstOrDefault(hex => hex.Terrain == TerrainKind.Mountain);
        StrategicHex? plains = map.Hexes.Values.FirstOrDefault(hex => hex.Terrain == TerrainKind.Plains);
        return (mountain?.Cell ?? map.Hexes.Keys.First(), plains?.Cell ?? map.Hexes.Keys.Last());
    }

    /// <summary>Gives the sample coins of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rule of <see cref="Coins"/>.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Coins on distinct hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    private static ImmutableArray<SampleCoin> CoinsFor(GameMap map)
    {
        (HexCell steep, HexCell flat) = TestHexes(map);
        List<SampleCoin> coins = [];
        HashSet<HexCell> used = [];

        void Add(HexCell? cell, int count, int side)
        {
            if (cell is HexCell chosen && map.Hexes.ContainsKey(chosen) && used.Add(chosen))
            {
                coins.Add(new SampleCoin(chosen, count, side, SampleCoin.TypeAt(coins.Count)));
            }
        }

        HexCell? Beside(HexCell origin) => HexGrid.Disk(origin, 1).Where(cell => cell != origin && map.Hexes.ContainsKey(cell) && !used.Contains(cell)).Cast<HexCell?>().FirstOrDefault();

        Add(flat, 1, 0);
        Add(steep, 1, 0);
        Add(Beside(flat), 3, 1);
        Add(Beside(steep), 3, 1);
        for (int side = 0; side < Math.Min(map.Homes.Length, Palette.Length); side++)
        {
            if (map.Homes[side].Hexes.Length > 0)
            {
                Add(map.Homes[side].Hexes[0], 1, side);
            }
        }

        return [.. coins];
    }

    /// <summary>Gives the sample route of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rule of <see cref="Route"/>.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A path of hexes, or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    private static ImmutableArray<HexCell> RouteFor(GameMap map)
    {
        int resolution = map.Profile.Resolutions.Strategic;
        (LatLng start, LatLng end) = map.Profile.IsGlobal
            ? (new LatLng(36.0, 138.0), new LatLng(37.0, -122.0))
            : (new LatLng(50.1, 8.7), new LatLng(41.9, 12.5));
        HexCell from = HexGrid.CellAt(start, resolution);
        HexCell to = HexGrid.CellAt(end, resolution);
        if (!map.Hexes.ContainsKey(from) || !map.Hexes.ContainsKey(to))
        {
            if (map.Homes.Length < 2 || map.Homes[0].Hexes.Length == 0 || map.Homes[1].Hexes.Length == 0)
            {
                return [];
            }

            from = map.Homes[0].Hexes[0];
            to = map.Homes[1].Hexes[0];
        }

        ImmutableArray<HexCell>? path = HexRange.Path(from, to);
        return path is { Length: > 1 } found ? found : [];
    }

    /// <summary>Gives the look of each cell of a surface.</summary>
    /// <remarks>
    /// <para>Purpose: Ground from the terrain, the side's border, whether it is explored, and selection.</para>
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
            bool explored = !Unexplored.Contains(cell);
            return new CellLook { Ground = ground, Side = held ? colors[side] : default, HasBorder = held, Explored = explored, Selected = selected == cell, Terrain = explored ? hex?.Terrain : null };
        })];
    }
}
