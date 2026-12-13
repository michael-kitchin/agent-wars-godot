namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the combat exports of the running reference in <c>reference/combat-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests 60 crowded turns, 15 cases of automatic fire and 18 weather cases from the reference.</para>
/// <para>When to use: Call <see cref="Turns"/>, <see cref="Fire"/> or <see cref="Weather"/> once in a test class.</para>
/// <para>Expected outcome: The cases of one file, in file order. For turns and fire, argument 0 is the match and argument 1 the seed. For weather, the arguments are the map, the level, the start month and the turn.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest.</para>
/// </remarks>
public static class ExportedCombat
{
    /// <summary>The shared reader for the <c>ExportedCombat</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("ExportedCombat");

    /// <summary>Reads the 60 single turns full of combat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the state, the orders, the dice and the next state of each turn.</para>
    /// <para>When to use: At the start of a combat replay test.</para>
    /// <para>Expected outcome: 60 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Turns() => Files.Read("turns");

    /// <summary>Reads the 15 cases of automatic fire.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the standing orders of one AI seat and the orders they generate.</para>
    /// <para>When to use: At the start of an automatic fire test.</para>
    /// <para>Expected outcome: 15 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Fire() => Files.Read("fire");

    /// <summary>Reads the 18 weather cases.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the weather of each hex, the birth tags and a few moves for one map, level, month and turn.</para>
    /// <para>When to use: At the start of a weather test.</para>
    /// <para>Expected outcome: 18 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Weather() => Files.Read("weather");
}
