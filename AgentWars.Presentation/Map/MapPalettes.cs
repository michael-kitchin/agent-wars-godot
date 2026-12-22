using System.Collections.Immutable;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>The map palettes that exist.</summary>
/// <remarks>
/// <para>Purpose: Holds each whole palette and finds one by the word of the <c>palette=</c> launch option.</para>
/// <para>When to use: By <see cref="MapPaletteChoice"/> for the default, by the launch options, by the Map palette setting and by tests that run over every palette.</para>
/// <para>Expected outcome: <see cref="Classic"/> holds the colors that the map always had and <see cref="Default"/> is the one that a new player gets. Every palette in <see cref="All"/> has a unique name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapPalettes
{
    /// <summary>The terrain kinds in the order that the tables below list them.</summary>
    private static readonly TerrainKind[] Kinds =
        [TerrainKind.Arctic, TerrainKind.Coastal, TerrainKind.Desert, TerrainKind.Forest, TerrainKind.Mountain, TerrainKind.Plains, TerrainKind.Water, TerrainKind.Wetlands];

    /// <summary>The hint kinds in the order that <see cref="Hints"/> lists them.</summary>
    private static readonly HintKind[] HintOrder =
        [HintKind.Tree, HintKind.Dune, HintKind.Rock, HintKind.GrassTuft, HintKind.IceFloe, HintKind.Reed, HintKind.Block];

    /// <summary>The palette that the map had before the calmer default.</summary>
    /// <remarks>
    /// <para>Purpose: The colors the map always had, kept as a choice on This computer and as the reference of a comparison.</para>
    /// <para>When to use: When the player picks Classic, and in tests that pin the old numbers.</para>
    /// <para>Expected outcome: The same colors as before palettes existed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPalette Classic { get; } = new()
    {
        Name = "classic",
        Purpose = "The colors the map had before the calmer default, kept as a choice.",
        Terrain = Terrains("D4E3F0", "B9C49A", "D9B77A", "3E6B3A", "8E8376", "A4B46C", "A9BCCD", "5E8F7A"),
        UnexploredLand = RgbColor.FromHex("E8E4D8"),
        ExploredSea = RgbColor.FromHex("15335A"),
        UnexploredSea = RgbColor.FromHex("234870"),
        MaterialStrength = Strengths(0.08, 0.12, 0.16, 0.30, 0.20, 0.18, 0.08, 0.28),
        ShallowTint = RgbColor.FromHex("3C7BA0"),
        ShallowStrength = 0.45,
        Coast = Line("A8D4EA", 1.0, 1.5, "0C2740", 0.95, 3.4),
        National = Line("2A2140", 1.0, 2.2, "FFF6DC", 0.8, 4.8),
        State = Line("2A2140", 0.95, 1.1, "FFF6DC", 0.6, 2.6, 4.0, 3.0),
        Road = Line("FFF3C8", 1.0, 2.0, "3A2410", 0.9, 3.6),
        Railway = Line("FFFFFF", 1.0, 1.3, "15171A", 1.0, 3.0, 5.0, 6.0),
        Hints = Hints("29522E", "B88F4E", "7A6A58", "6E8F45", "A8C4DC", "4E6E40", "9A948A"),
        LandName = new PlaceNameInk(RgbColor.FromHex("1B1E23"), RgbColor.FromHex("FFFFFF"), 0.85),
        CityName = new PlaceNameInk(RgbColor.FromHex("000000"), RgbColor.FromHex("FFFFFF"), 0.85),
        WaterName = new PlaceNameInk(RgbColor.FromHex("C9E1F0"), RgbColor.FromHex("0F1A26"), 0.9),
        HazeColor = RgbColor.FromHex("B9C8D6"),
        HazeNear = 0.05,
        HazeFar = 0.16,
        HexEdge = (0.04, 0.05, 0.07),
        HexEdgeUnexplored = (0.4, 0.43, 0.48),
        GridOpacity = 0.85,
        GridOpacityUnexplored = 0.7,
    };

    /// <summary>The hues of <see cref="Classic"/> with less of everything: softer fills, weaker ground texture, a paler hex grid and less haze.</summary>
    /// <remarks>
    /// <para>Purpose: The smallest step from Classic toward a calmer map, so the map still looks like itself.</para>
    /// <para>When to use: When the player picks Calm in the Map palette setting, or with <c>palette=calm</c>.</para>
    /// <para>Expected outcome: Every terrain class stays apart from the others, and every line and name still reads on every ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPalette Calm { get; } = Classic with
    {
        Name = "calm",
        Purpose = "The hues of Classic with less of everything: softer fills, weaker ground texture, a paler hex grid and less haze.",
        Terrain = Terrains("DDE8F1", "C3CBA6", "D8BF8E", "506C46", "948C80", "ADB882", "B3C3D0", "70937F"),
        MaterialStrength = Strengths(0.05, 0.07, 0.10, 0.18, 0.12, 0.11, 0.05, 0.17),
        ExploredSea = RgbColor.FromHex("1B3A5E"),
        UnexploredSea = RgbColor.FromHex("2C4F78"),
        ShallowStrength = 0.35,
        HazeNear = 0.03,
        HazeFar = 0.10,
        HexEdge = (0.10, 0.12, 0.15),
        HexEdgeUnexplored = (0.5, 0.53, 0.57),
        GridOpacity = 0.5,
        GridOpacityUnexplored = 0.4,
    };

    /// <summary>Fewer color families: the greens share one family, the earth tones another, and the lines and hints use fewer inks.</summary>
    /// <remarks>
    /// <para>Purpose: The calmer map that the user chose as the default, after side-by-side pictures showed that the noise came from the number of hues more than from their strength.</para>
    /// <para>When to use: Through <see cref="Default"/>, when the player picks Fewer in the Map palette setting, or with <c>palette=fewer</c>.</para>
    /// <para>Expected outcome: Plains, forest, wetlands and coast read as greens that differ in lightness, desert and mountain as earth tones, with no teal or purple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPalette Fewer { get; } = Classic with
    {
        Name = "fewer",
        Purpose = "Fewer color families: greens that differ in lightness, earth tones, pale ice and water, and fewer inks for the lines and hints.",
        Terrain = Terrains("E0E8EF", "C7CBA2", "D5BC8C", "4C6E45", "978E80", "A9B87C", "B3C2CE", "7D9F73"),
        MaterialStrength = Strengths(0.05, 0.08, 0.10, 0.20, 0.14, 0.12, 0.05, 0.18),
        ExploredSea = RgbColor.FromHex("1B3A5E"),
        UnexploredSea = RgbColor.FromHex("2C4F78"),
        ShallowStrength = 0.35,
        Railway = Line("FFF3C8", 1.0, 1.3, "15171A", 1.0, 3.0, 5.0, 6.0),
        Hints = Hints("2C4A2C", "9C8460", "84796A", "5F7A3C", "B3C7D8", "4F6E42", "9A948A"),
        HazeNear = 0.03,
        HazeFar = 0.10,
        HexEdge = (0.10, 0.12, 0.15),
        HexEdgeUnexplored = (0.5, 0.53, 0.57),
        GridOpacity = 0.55,
        GridOpacityUnexplored = 0.45,
    };

    /// <summary>The land hues and the border ink of the reference's Standard theme, on the map's dark sea.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's map is light and quiet, and this shows how far its land colors go on the 3D map. Its light sea is not used because the water names and the fog of war need a dark sea.</para>
    /// <para>When to use: When the player picks Standard in the Map palette setting, or with <c>palette=standard</c>.</para>
    /// <para>Expected outcome: Greens, a lavender mountain, a teal coast and a tan desert after the reference's default hex colors, and its slate border ink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPalette Standard { get; } = Classic with
    {
        Name = "standard",
        Purpose = "The land hues of the reference's Standard theme (its default hex colors, softened) and its slate border ink, on a mid-blue sea.",
        Terrain = Terrains("E1ECF6", "A3C9C4", "DDBF86", "6FAA7A", "B3A0C6", "B0C58C", "9CC0E6", "7FB69F"),
        MaterialStrength = Strengths(0.05, 0.08, 0.10, 0.18, 0.12, 0.11, 0.05, 0.16),
        ExploredSea = RgbColor.FromHex("3A6890"),
        UnexploredSea = RgbColor.FromHex("4F7FA6"),
        ShallowStrength = 0.30,
        National = Line("33414F", 1.0, 2.2, "FFF6DC", 0.8, 4.8),
        State = Line("33414F", 1.0, 1.1, "FFF6DC", 0.85, 2.6, 4.0, 3.0),
        Hints = Hints("3F7A4C", "B89B5E", "8A7A9A", "7C9E55", "B8D0E4", "5C8A5A", "9A948A"),
        HazeNear = 0.03,
        HazeFar = 0.10,
        HexEdge = (0.19, 0.22, 0.25),
        HexEdgeUnexplored = (0.45, 0.5, 0.55),
        GridOpacity = 0.5,
        GridOpacityUnexplored = 0.4,
    };

    /// <summary>Every palette, the default first.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test or a comparison walk all of them.</para>
    /// <para>When to use: By <see cref="TryFind"/> and by theories over every palette.</para>
    /// <para>Expected outcome: Palettes with unique names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<MapPalette> All { get; } = [Fewer, Classic, Calm, Standard];

    /// <summary>The palette that a player gets who chose none.</summary>
    /// <remarks>
    /// <para>Purpose: The user chose the palette with fewer color families as the map's default.</para>
    /// <para>When to use: When no <c>palette=</c> option is given and the settings file holds no palette.</para>
    /// <para>Expected outcome: <see cref="Fewer"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MapPalette Default => Fewer;

    /// <summary>Finds a palette by its name.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the word of the <c>palette=</c> launch option.</para>
    /// <para>When to use: When parsing the launch options.</para>
    /// <para>Expected outcome: True with the palette when the name matches one, ignoring case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="palette">The palette, or <see cref="Default"/> when no palette has the name.</param>
    public static bool TryFind(string? name, out MapPalette palette)
    {
        foreach (MapPalette candidate in All)
        {
            if (string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                palette = candidate;
                return true;
            }
        }

        palette = Default;
        return false;
    }

    /// <summary>Makes the terrain colors from hex words in the order Arctic, Coastal, Desert, Forest, Mountain, Plains, Water, Wetlands.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each palette's table to one line.</para>
    /// <para>When to use: By the palettes above.</para>
    /// <para>Expected outcome: A color for each kind.</para>
    /// <para>Exceptions: A format exception for a word that is not six hex digits.</para>
    /// </remarks>
    /// <param name="hex">The eight words.</param>
    internal static ImmutableDictionary<TerrainKind, RgbColor> Terrains(params string[] hex) =>
        Kinds.Zip(hex, (kind, word) => KeyValuePair.Create(kind, RgbColor.FromHex(word))).ToImmutableDictionary();

    /// <summary>Makes the material strengths in the order of <see cref="Terrains"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each palette's table to one line.</para>
    /// <para>When to use: By the palettes above.</para>
    /// <para>Expected outcome: A strength for each kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The eight strengths.</param>
    internal static ImmutableDictionary<TerrainKind, double> Strengths(params double[] values) =>
        Kinds.Zip(values, (kind, value) => KeyValuePair.Create(kind, value)).ToImmutableDictionary();

    /// <summary>Makes a ground line style.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each palette's table short.</para>
    /// <para>When to use: By the palettes above.</para>
    /// <para>Expected outcome: A style with the given core and outline.</para>
    /// <para>Exceptions: A format exception for a word that is not six hex digits.</para>
    /// </remarks>
    /// <param name="core">The core color.</param>
    /// <param name="coreOpacity">The core's opacity.</param>
    /// <param name="coreWidth">The core's width in pixels.</param>
    /// <param name="outline">The outline color.</param>
    /// <param name="outlineOpacity">The outline's opacity.</param>
    /// <param name="fullWidth">The whole line's width in pixels.</param>
    /// <param name="dashOn">The dash length in pixels, or 0 for a solid line.</param>
    /// <param name="dashOff">The gap length in pixels.</param>
    internal static GroundLineStyle Line(string core, double coreOpacity, double coreWidth, string outline, double outlineOpacity, double fullWidth, double dashOn = 0.0, double dashOff = 0.0) => new()
    {
        Core = RgbColor.FromHex(core),
        CoreOpacity = coreOpacity,
        CoreWidth = coreWidth,
        Outline = RgbColor.FromHex(outline),
        OutlineOpacity = outlineOpacity,
        FullWidth = fullWidth,
        DashOn = dashOn,
        DashOff = dashOff,
    };

    /// <summary>Makes the hint colors in the order Tree, Dune, Rock, GrassTuft, IceFloe, Reed, Block.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each palette's table to one line.</para>
    /// <para>When to use: By the palettes above.</para>
    /// <para>Expected outcome: A color for each kind of hint.</para>
    /// <para>Exceptions: A format exception for a word that is not six hex digits.</para>
    /// </remarks>
    /// <param name="hex">The seven words.</param>
    internal static ImmutableDictionary<HintKind, RgbColor> Hints(params string[] hex) =>
        HintOrder.Zip(hex, (kind, word) => KeyValuePair.Create(kind, RgbColor.FromHex(word))).ToImmutableDictionary();
}
