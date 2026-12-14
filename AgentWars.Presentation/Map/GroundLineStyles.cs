namespace AgentWars.Presentation.Map;

/// <summary>The style of each kind of ground line.</summary>
/// <remarks>
/// <para>Purpose: One table holds the look of every line, so the colors and widths are tested together. Two rules hold for them: each kind reads against every ground color, and no two kinds can be taken for each other. The tests of this table check both.</para>
/// <para>When to use: When a line is drawn, or when a test judges how lines read.</para>
/// <para>Expected outcome: A style for every kind. A disputed state border has the style of a state border.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundLineStyles
{
    /// <summary>The coastline: pale water-blue over a dark blue outline.</summary>
    private static readonly GroundLineStyle Coast = new()
    {
        Core = RgbColor.FromHex("A8D4EA"),
        CoreOpacity = 1.0,
        CoreWidth = 1.5,
        Outline = RgbColor.FromHex("0C2740"),
        OutlineOpacity = 0.95,
        FullWidth = 3.4,
    };

    /// <summary>The national border: dark violet over a cream outline.</summary>
    private static readonly GroundLineStyle National = new()
    {
        Core = RgbColor.FromHex("2A2140"),
        CoreOpacity = 1.0,
        CoreWidth = 2.2,
        Outline = RgbColor.FromHex("FFF6DC"),
        OutlineOpacity = 0.8,
        FullWidth = 4.8,
    };

    /// <summary>The disputed national border: the national border with a dashed core.</summary>
    private static readonly GroundLineStyle DisputedNational = National with { DashOn = 2.0, DashOff = 4.0 };

    /// <summary>The state border: the national colors, thinner and dashed.</summary>
    private static readonly GroundLineStyle State = new()
    {
        Core = RgbColor.FromHex("2A2140"),
        CoreOpacity = 0.95,
        CoreWidth = 1.1,
        Outline = RgbColor.FromHex("FFF6DC"),
        OutlineOpacity = 0.45,
        FullWidth = 2.6,
        DashOn = 4.0,
        DashOff = 3.0,
    };

    /// <summary>The road: cream over a dark brown outline.</summary>
    private static readonly GroundLineStyle RoadStyle = new()
    {
        Core = RgbColor.FromHex("FFF3C8"),
        CoreOpacity = 1.0,
        CoreWidth = 2.0,
        Outline = RgbColor.FromHex("3A2410"),
        OutlineOpacity = 0.9,
        FullWidth = 3.6,
    };

    /// <summary>The railway: a dashed white core over a near-black outline.</summary>
    private static readonly GroundLineStyle RailwayStyle = new()
    {
        Core = RgbColor.FromHex("FFFFFF"),
        CoreOpacity = 1.0,
        CoreWidth = 1.3,
        Outline = RgbColor.FromHex("15171A"),
        OutlineOpacity = 1.0,
        FullWidth = 3.0,
        DashOn = 5.0,
        DashOff = 6.0,
    };

    /// <summary>Gives the style of a kind of line.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup.</para>
    /// <para>When to use: When a line is drawn.</para>
    /// <para>Expected outcome: The kind's style.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public static GroundLineStyle Of(GroundLineKind kind) => kind switch
    {
        GroundLineKind.Coastline => Coast,
        GroundLineKind.NationalBorder => National,
        GroundLineKind.DisputedNationalBorder => DisputedNational,
        GroundLineKind.StateBorder or GroundLineKind.DisputedStateBorder => State,
        GroundLineKind.Road => RoadStyle,
        GroundLineKind.Railway => RailwayStyle,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of ground line."),
    };
}
