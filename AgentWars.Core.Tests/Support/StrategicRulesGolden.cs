namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the movement, route, production and whole-turn results in <c>reference/strategic-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the parity tests what the reference's own rules answered for terrain, moves, routes, production passes and played matches.</para>
/// <para>When to use: Call one method once in a test class.</para>
/// <para>Expected outcome: Every case of the file, in file order, after the hash and count checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicRulesGolden
{
    /// <summary>The shared reader for the <c>StrategicRulesGolden</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("StrategicRulesGolden");

    /// <summary>Reads the terrain flags and sea access, one case for each of the 24 maps.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the rugged, arctic, city and sea access hex lists of each map.</para>
    /// <para>When to use: At the start of a terrain trait test.</para>
    /// <para>Expected outcome: 24 cases whose only argument is the map ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Terrain() => Files.Read("terrain");

    /// <summary>Reads the one-turn destinations of sampled units.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies where one unit of each land and sea type can go in one turn.</para>
    /// <para>When to use: At the start of a one-turn move test.</para>
    /// <para>Expected outcome: 570 cases whose arguments are the map ID, the unit type and the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Destinations() => Files.Read("destinations");

    /// <summary>Reads the planned routes of sampled units.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cells, turns and warnings of routes that do not avoid enemies.</para>
    /// <para>When to use: At the start of a route test.</para>
    /// <para>Expected outcome: 2964 cases whose arguments are the map ID, the unit type, the origin and the destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Routes() => Files.Read("routes");

    /// <summary>Reads the control and production passes.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what one control pass and one production pass do on random units and queues.</para>
    /// <para>When to use: At the start of a control or production test.</para>
    /// <para>Expected outcome: 40 cases whose arguments are the match, the seed and the pass number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Passes() => Files.Read("passes");

    /// <summary>Reads the three played matches.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the edits, moves and states of whole scripted turns.</para>
    /// <para>When to use: At the start of a whole-turn test.</para>
    /// <para>Expected outcome: 3 cases whose arguments are the match and the seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Matches() => Files.Read("matches");
}
