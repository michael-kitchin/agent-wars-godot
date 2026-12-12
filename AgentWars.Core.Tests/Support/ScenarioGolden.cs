namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the maps and starting positions in <c>reference/scenarios</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the parity tests the reference's own loaded maps and new matches.</para>
/// <para>When to use: Call <see cref="Maps"/> or <see cref="Starts"/> once in a test class.</para>
/// <para>Expected outcome: Every case of the file, in file order, after the hash and count checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScenarioGolden
{
    /// <summary>The shared reader for the <c>ScenarioGolden</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("ScenarioGolden");

    /// <summary>Reads the loaded maps, one case for each of the 24 maps.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the profile, homes, strategic hexes and feature hash of each map.</para>
    /// <para>When to use: At the start of a map parity test.</para>
    /// <para>Expected outcome: 24 cases whose first argument is the map ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Maps() => Files.Read("maps");

    /// <summary>Reads the new matches, 35 in all.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seats, opening units and control that the reference started with.</para>
    /// <para>When to use: At the start of a seeding parity test.</para>
    /// <para>Expected outcome: 35 cases whose arguments are the map ID, the home IDs, the seat kinds and the seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Starts() => Files.Read("starts");
}
