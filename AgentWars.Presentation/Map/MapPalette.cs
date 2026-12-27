using System.Collections.Immutable;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>Every color and color strength that the map surface reads and that a calmer look may change.</summary>
/// <remarks>
/// <para>Purpose: One whole palette for the ground, the sea, the lines, the hints, the place names, the haze and the hex grid, so the map's colors can be compared as sets and chosen as one. The seat colors, the coins, the lighting and the console's chrome are not part of it.</para>
/// <para>When to use: Pick one with <see cref="MapPalettes"/>, and read the chosen one through <see cref="MapPaletteChoice"/>. A test passes a palette in by hand.</para>
/// <para>Expected outcome: An immutable value. Every <see cref="TerrainKind"/>, every <see cref="GroundLineKind"/> and every <see cref="HintKind"/> has a value.</para>
/// <para>Exceptions: The lookups throw an argument out of range exception for a kind that has none.</para>
/// </remarks>
public sealed record MapPalette
{
    /// <summary>The word that the <c>palette=</c> launch option uses.</summary>
    public required string Name { get; init; }

    /// <summary>One sentence on what the palette is for.</summary>
    public required string Purpose { get; init; }

    /// <summary>The mean color of each kind of terrain. Water is the color of polar water, which has no coast to tint it.</summary>
    public required ImmutableDictionary<TerrainKind, RgbColor> Terrain { get; init; }

    /// <summary>The color of land that the seat has not explored.</summary>
    public required RgbColor UnexploredLand { get; init; }

    /// <summary>The color of sea that the seat has explored.</summary>
    public required RgbColor ExploredSea { get; init; }

    /// <summary>The color of sea that the seat has not explored.</summary>
    public required RgbColor UnexploredSea { get; init; }

    /// <summary>How far each kind's ground material darkens and lightens its mean color, from 0 to 1.</summary>
    public required ImmutableDictionary<TerrainKind, double> MaterialStrength { get; init; }

    /// <summary>The tint that shallow water takes near a coast.</summary>
    public required RgbColor ShallowTint { get; init; }

    /// <summary>How strongly the shallow tint shows at the shore.</summary>
    public required double ShallowStrength { get; init; }

    /// <summary>The coastline.</summary>
    public required GroundLineStyle Coast { get; init; }

    /// <summary>A national border. A disputed one is the same line, dashed.</summary>
    public required GroundLineStyle National { get; init; }

    /// <summary>A state border, disputed or not.</summary>
    public required GroundLineStyle State { get; init; }

    /// <summary>A road.</summary>
    public required GroundLineStyle Road { get; init; }

    /// <summary>A railway.</summary>
    public required GroundLineStyle Railway { get; init; }

    /// <summary>The color of each kind of terrain hint.</summary>
    public required ImmutableDictionary<HintKind, RgbColor> Hints { get; init; }

    /// <summary>The ink and halo of the names of land places.</summary>
    public required PlaceNameInk LandName { get; init; }

    /// <summary>The ink and halo of the names of cities.</summary>
    public required PlaceNameInk CityName { get; init; }

    /// <summary>The ink and halo of the names of waters.</summary>
    public required PlaceNameInk WaterName { get; init; }

    /// <summary>The color that distant ground fades toward.</summary>
    public required RgbColor HazeColor { get; init; }

    /// <summary>How much haze the nearest view has, from 0 to 1.</summary>
    public required double HazeNear { get; init; }

    /// <summary>How much haze the farthest view has, from 0 to 1.</summary>
    public required double HazeFar { get; init; }

    /// <summary>The thin hex edge over explored ground, as shader numbers from 0 to 1.</summary>
    public required (double R, double G, double B) HexEdge { get; init; }

    /// <summary>The thin hex edge over unexplored ground, as shader numbers from 0 to 1.</summary>
    public required (double R, double G, double B) HexEdgeUnexplored { get; init; }

    /// <summary>How solid the hex edge is over explored ground.</summary>
    public required double GridOpacity { get; init; }

    /// <summary>How solid the hex edge is over unexplored ground.</summary>
    public required double GridOpacityUnexplored { get; init; }

    /// <summary>Gives the mean color of a kind of terrain.</summary>
    /// <remarks>
    /// <para>Purpose: One lookup for every reader.</para>
    /// <para>When to use: Wherever a ground color is needed.</para>
    /// <para>Expected outcome: The color.</para>
    /// <para>Exceptions: An argument out of range exception for a kind that has no color.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public RgbColor ColorOf(TerrainKind kind) => Terrain.TryGetValue(kind, out RgbColor color) ? color : throw new ArgumentOutOfRangeException(nameof(kind));

    /// <summary>Gives the strength of a kind's ground material.</summary>
    /// <remarks>
    /// <para>Purpose: One lookup for every reader.</para>
    /// <para>When to use: When building a <see cref="TerrainMaterial"/>.</para>
    /// <para>Expected outcome: The strength.</para>
    /// <para>Exceptions: An argument out of range exception for a kind that has none.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public double StrengthOf(TerrainKind kind) => MaterialStrength.TryGetValue(kind, out double strength) ? strength : throw new ArgumentOutOfRangeException(nameof(kind));

    /// <summary>Gives the style of a kind of ground line.</summary>
    /// <remarks>
    /// <para>Purpose: One lookup for every reader.</para>
    /// <para>When to use: When a line is drawn.</para>
    /// <para>Expected outcome: The style. A disputed national border is the national border, dashed 2 on and 4 off.</para>
    /// <para>Exceptions: An argument out of range exception for a kind that has none.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public GroundLineStyle LineOf(GroundLineKind kind) => kind switch
    {
        GroundLineKind.Coastline => Coast,
        GroundLineKind.NationalBorder => National,
        GroundLineKind.DisputedNationalBorder => National with { DashOn = 2.0, DashOff = 4.0 },
        GroundLineKind.StateBorder or GroundLineKind.DisputedStateBorder => State,
        GroundLineKind.Road => Road,
        GroundLineKind.Railway => Railway,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of ground line."),
    };

    /// <summary>Gives the color of a kind of hint.</summary>
    /// <remarks>
    /// <para>Purpose: One lookup for every reader.</para>
    /// <para>When to use: When a hint is drawn.</para>
    /// <para>Expected outcome: The color. Rubble has the one color of <see cref="MapColors.Rubble"/> on every palette, and a deciduous tree takes a tree's color.</para>
    /// <para>Exceptions: An argument out of range exception for a kind that has none.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public RgbColor HintOf(HintKind kind)
    {
        HintKind listed = kind == HintKind.DeciduousTree ? HintKind.Tree : kind;
        return listed == HintKind.Rubble ? MapColors.Rubble : Hints.TryGetValue(listed, out RgbColor color) ? color : throw new ArgumentOutOfRangeException(nameof(kind));
    }
}
