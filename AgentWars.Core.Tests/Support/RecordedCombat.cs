using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>One recorded turn with its combat facts.</summary>
/// <remarks>
/// <para>Purpose: Pairs the match settings and the turn number with the facts of the turn's fights.</para>
/// <para>When to use: Made by <see cref="RecordedCombat"/>, and used by every test that replays a recorded fight.</para>
/// <para>Expected outcome: The fields as recorded, with no change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Match">The four bonus levels and the start month.</param>
/// <param name="Turn">The number of the resolved turn.</param>
/// <param name="Result">The recorded fields of the turn.</param>
public sealed record RecordedCombatTurn(JsonElement Match, int Turn, JsonElement Result);

/// <summary>Reads the combat facts of the two recorded matches in <c>reference/recordings/combat</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests the orders, dice, losses and next-turn positions of every recorded turn.</para>
/// <para>When to use: Call <see cref="FogOff"/> or <see cref="FogOn"/> once in a test class.</para>
/// <para>Expected outcome: One <see cref="RecordedCombatTurn"/> for each resolved turn, in turn order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordedCombat
{
    /// <summary>The shared reader for the <c>RecordedCombat</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedCombat");

    /// <summary>Reads the match with fog of war off.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 14 resolved turns.</para>
    /// <para>When to use: At the start of a recorded combat test.</para>
    /// <para>Expected outcome: 14 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedCombatTurn> FogOff() => Read("fog-off");

    /// <summary>Reads the match with fog of war on.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 13 resolved turns.</para>
    /// <para>When to use: At the start of a recorded combat fog test.</para>
    /// <para>Expected outcome: 13 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedCombatTurn> FogOn() => Read("fog-on");

    /// <summary>Reads one extract and wraps each case.</summary>
    /// <remarks>
    /// <para>Purpose: Splits each case into its match, turn and result.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The turns in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The manifest name of the extract.</param>
    private static List<RecordedCombatTurn> Read(string name) =>
        [.. Files.Read(name).Select(entry => new RecordedCombatTurn(entry.Args[0], entry.Args[1].GetInt32(), entry.Answer))];
}
