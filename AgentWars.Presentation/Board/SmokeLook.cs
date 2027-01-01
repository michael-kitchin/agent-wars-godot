using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Where a plume of smoke may rise from: a heap of rubble, or a lost cell that has none.</summary>
/// <param name="Hex">The hex, or in a battle the cell, whose hash picks and times its plumes.</param>
/// <param name="Index">The source's number in that hex.</param>
/// <param name="X">The place across the map in world units.</param>
/// <param name="Z">The place down the map.</param>
/// <param name="Top">The height above the ground that the smoke starts from.</param>
public readonly record struct SmokeSource(string Hex, int Index, double X, double Z, double Top)
{
    /// <summary>How much larger than a single heap's plume the source's plume is.</summary>
    public double Growth { get; init; } = 1.0;
}

/// <summary>One plume of smoke.</summary>
/// <param name="X">The place across the map in world units.</param>
/// <param name="Z">The place down the map.</param>
/// <param name="Base">The height above the ground that it starts from.</param>
/// <param name="Seed">A share from 0 up to 1 that shapes its puffs.</param>
/// <param name="Period">The seconds that one puff takes to rise and fade.</param>
/// <param name="Phase">The share of a period by which the plume is ahead.</param>
public readonly record struct SmokePlume(double X, double Z, double Base, double Seed, double Period, double Phase)
{
    /// <summary>How much larger than a single heap's plume it is, which a merged heap's plume is.</summary>
    public double Growth { get; init; } = 1.0;
}

/// <summary>How the smoke over rubble looks and which plumes rise.</summary>
/// <remarks>
/// <para>Purpose: The one place for the numbers and rules of the smoke. The client's <c>smoke.gdshader</c> draws the puffs.</para>
/// <para>When to use: When rubble is shown.</para>
/// <para>Expected outcome: Constants, and plumes that are the same for a hex whenever they are chosen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SmokeLook
{
    /// <summary>The most plumes that rise from one hex of the world map.</summary>
    public const int PlumesPerHex = 6;

    /// <summary>The most plumes on the world map.</summary>
    public const int MostPlumes = 300;

    /// <summary>The most plumes that rise from one rubble cell of a battle, which is drawn as wide as a hex of the world map.</summary>
    public const int PlumesPerCell = 3;

    /// <summary>The most plumes on a battle's map.</summary>
    public const int MostBattlePlumes = 60;

    /// <summary>The puffs of one plume.</summary>
    public const int PuffsPerPlume = 24;

    /// <summary>How high a puff rises, in world units.</summary>
    public const double Rise = 4.0;

    /// <summary>How far the wind carries a puff downwind over its rise, in world units. The wind blows toward increasing X, as the cloud decks drift.</summary>
    public const double Drift = 2.4;

    /// <summary>The width of a puff as it leaves the rubble.</summary>
    public const double StartWidth = 0.35;

    /// <summary>The width of a puff as it fades out.</summary>
    public const double EndWidth = 1.5;

    /// <summary>The opacity of a fresh puff, low so that smoke hides nothing that a player reads.</summary>
    public const double Opacity = 0.75;

    /// <summary>The shortest rise of a puff, in seconds.</summary>
    public const double PeriodMin = 10.0;

    /// <summary>The longest rise of a puff, in seconds.</summary>
    public const double PeriodMax = 14.0;

    /// <summary>The share of its speed that smoke keeps under Reduce motion.</summary>
    public const double ReducedRate = 0.25;

    /// <summary>How much larger a plume is on a battle's map, whose cells are drawn larger.</summary>
    public const double BattleScale = 1.8;

    /// <summary>The hexes across the view up to which world-map smoke shows in full. The close view shows about 9.</summary>
    public const double FullHexes = 12.0;

    /// <summary>The hexes across the view from which no world-map smoke is drawn.</summary>
    public const double GoneHexes = 16.0;

    /// <summary>The color of smoke as it leaves the rubble.</summary>
    public static readonly RgbColor Dark = new(0x2F, 0x2B, 0x2A);

    /// <summary>The color of smoke as it thins out.</summary>
    public static readonly RgbColor Pale = new(0x9C, 0x9B, 0x9A);

    /// <summary>Gives the strength of the smoke by how much map lies across the view.</summary>
    /// <param name="hexesAcross">The hexes across the view (<see cref="WeatherZoom.HexesAcross"/>).</param>
    /// <param name="plumeScale">The size of the scene's plumes: 1 on the world map and <see cref="BattleScale"/> in a battle, whose larger plumes show from as much farther out.</param>
    /// <returns>1 up to <see cref="FullHexes"/> times the scale, 0 from <see cref="GoneHexes"/> times the scale, and a straight line between.</returns>
    public static double Strength(double hexesAcross, double plumeScale) => Math.Clamp((GoneHexes - (hexesAcross / plumeScale)) / (GoneHexes - FullHexes), 0.0, 1.0);

    /// <summary>Picks the plumes from the sources.</summary>
    /// <remarks>
    /// <para>Purpose: Each hex gets up to <paramref name="perHex"/> plumes, chosen by a hash of the hex, and the map up to <paramref name="most"/>, taking every hex's first plume before any hex's second.</para>
    /// <para>When to use: When the rubble of a map changes.</para>
    /// <para>Expected outcome: The same plumes for a hex whatever other hexes hold.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null sources.</para>
    /// </remarks>
    /// <param name="sources">Every place that smoke may rise from.</param>
    /// <param name="perHex">The most plumes of one hex.</param>
    /// <param name="most">The most plumes of the map.</param>
    public static IEnumerable<SmokePlume> Choose(IEnumerable<SmokeSource> sources, int perHex, int most) => Choose(sources, _ => perHex, most);

    /// <summary>Picks the plumes from the sources, with a limit of each hex's own.</summary>
    /// <remarks>
    /// <para>Purpose: A hex whose heaps are merged has fewer and larger plumes.</para>
    /// <para>When to use: When the rubble of the world map changes.</para>
    /// <para>Expected outcome: As the other form, with <paramref name="perHex"/> asked for each hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="sources">Every place that smoke may rise from.</param>
    /// <param name="perHex">Gives the most plumes of a hex.</param>
    /// <param name="most">The most plumes of the map.</param>
    public static IEnumerable<SmokePlume> Choose(IEnumerable<SmokeSource> sources, Func<string, int> perHex, int most)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(perHex);
        return sources
            .GroupBy(source => source.Hex, StringComparer.Ordinal)
            .SelectMany(hex => hex
                .OrderBy(source => HintPlacement.Unit($"{source.Hex}:smoke", source.Index, 0))
                .Take(perHex(hex.Key))
                .Select((source, rank) => (Source: source, Rank: rank)))
            .OrderBy(pick => pick.Rank)
            .ThenBy(pick => HintPlacement.Unit($"{pick.Source.Hex}:smoke", 0, 1))
            .ThenBy(pick => pick.Source.Hex, StringComparer.Ordinal)
            .Take(most)
            .Select(pick => PlumeOf(pick.Source));
    }

    private static SmokePlume PlumeOf(SmokeSource source)
    {
        string text = $"{source.Hex}:smoke";
        return new SmokePlume(
            source.X,
            source.Z,
            source.Top,
            HintPlacement.Unit(text, source.Index, 2),
            PeriodMin + ((PeriodMax - PeriodMin) * HintPlacement.Unit(text, source.Index, 3)),
            HintPlacement.Unit(text, source.Index, 4))
        {
            Growth = source.Growth,
        };
    }
}
