namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the tactical battle exports of the running reference in <c>reference/battle-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests battle starts, beats, exits, offers and marches from the reference.</para>
/// <para>When to use: Call <see cref="Starts"/>, <see cref="Beats"/>, <see cref="Exits"/>, <see cref="Offers"/> or <see cref="Moves"/> once in a test class.</para>
/// <para>Expected outcome: The cases of one file, in file order. Argument 0 of every file but the marches is the match and argument 1 the seed, as in the combat export.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest.</para>
/// </remarks>
public static class ExportedBattles
{
    /// <summary>The shared reader for the <c>ExportedBattles</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("ExportedBattles");

    /// <summary>Reads the battle starts.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a crowded strategic state, the placement draws and the snapshot that the reference built, or the failure.</para>
    /// <para>When to use: At the start of a placement test.</para>
    /// <para>Expected outcome: One case for each start. Arguments are the match, the seed, the hex and the battle id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Starts() => Files.Read("starts");

    /// <summary>Reads the beats of human battles and of AI-only battles played to their end.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the whole input of a beat (state, battle, stash, baseline, orders) and everything the beat changed.</para>
    /// <para>When to use: At the start of a beat test.</para>
    /// <para>Expected outcome: One case for each beat. Arguments are the match, the seed, the battle id and the beat number, and for AI-only battles a name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Beats() => Files.Read("beats");

    /// <summary>Reads the battle exits.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a battle with its stash and baseline, the exit that ended it, and the parents, notes and cargo that followed.</para>
    /// <para>When to use: At the start of an exit test.</para>
    /// <para>Expected outcome: One case for each exit. Arguments are the match, the seed, the battle id, the mode and the scenario.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Exits() => Files.Read("exits");

    /// <summary>Reads the turns that pause before melee.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the candidates, the probe and resume draws and the state after the decision.</para>
    /// <para>When to use: At the start of an offer test.</para>
    /// <para>Expected outcome: One case for each turn. Arguments are the match, the seed and the decision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Offers() => Files.Read("offers");

    /// <summary>Reads the planned marches.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the path, cost, first stop and refusal of one march on the footprint of a start.</para>
    /// <para>When to use: At the start of a march planner test.</para>
    /// <para>Expected outcome: One case for each march. Arguments are the map, the unit type, the two cells and the flags that name the start and the sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<GoldenCase> Moves() => Files.Read("moves");
}
