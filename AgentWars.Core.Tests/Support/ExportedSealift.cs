namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the sealift exports of the running reference in <c>reference/sealift-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests whole turns with boarding, cargo slot edits, landing hexes and the transports of Neutral from the reference.</para>
/// <para>When to use: Call <see cref="Turns"/>, <see cref="Slots"/>, <see cref="Hexes"/> or <see cref="Neutral"/> once in a test class.</para>
/// <para>Expected outcome: The cases of one file, in file order. Argument 0 is the match and argument 1 the seed, as in the combat export.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest.</para>
/// </remarks>
public static class ExportedSealift
{
    /// <summary>The shared reader for the <c>ExportedSealift</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("ExportedSealift");

    /// <summary>Reads the 30 whole turns with boarding orders and moves of units aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the state, the orders, the moves the reference kept and the next state of each turn.</para>
    /// <para>When to use: At the start of a whole-turn test.</para>
    /// <para>Expected outcome: 30 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Turns() => Files.Read("turns");

    /// <summary>Reads the 9 cases of cargo slot edits.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a state and 60 edits that follow each other, with the answer of each.</para>
    /// <para>When to use: At the start of a slot edit test.</para>
    /// <para>Expected outcome: 9 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Slots() => Files.Read("slots");

    /// <summary>Reads the 3 cases of boarding and unloading hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the control of a map and, for each hex, where each owner may board and unload.</para>
    /// <para>When to use: At the start of a transport hex test.</para>
    /// <para>Expected outcome: 3 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Hexes() => Files.Read("hexes");

    /// <summary>Reads the 15 cases of Neutral transports.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a state with loaded ships and air units of Neutral and what its preparation leaves.</para>
    /// <para>When to use: At the start of a Neutral transport test.</para>
    /// <para>Expected outcome: 15 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Neutral() => Files.Read("neutral");
}
