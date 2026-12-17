using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>One recorded tactical battle with its facts.</summary>
/// <remarks>
/// <para>Purpose: Pairs the match settings, the strategic turn and the battle id with the start, beats and end of the battle.</para>
/// <para>When to use: Made by <see cref="RecordedBattles"/>, and used by every test that replays a recorded battle.</para>
/// <para>Expected outcome: The fields as recorded, with no change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Match">The map, the four bonus levels, the start month, the game seed and the AI-only battle options.</param>
/// <param name="Turn">The strategic turn in which the battle was fought.</param>
/// <param name="BattleId">The id that the reference gave the battle.</param>
/// <param name="Result">The <c>start</c>, <c>beats</c> and <c>end</c> of the battle.</param>
public sealed record RecordedBattle(JsonElement Match, int Turn, string BattleId, JsonElement Result);

/// <summary>Reads the battles of the two recorded matches in <c>reference/recordings/battles</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests the start, each beat's orders, draws, dice and losses, and the end of every recorded battle.</para>
/// <para>When to use: Call <see cref="FogOff"/> or <see cref="FogOn"/> once in a test class.</para>
/// <para>Expected outcome: One <see cref="RecordedBattle"/> for each battle, in the order the battles began.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordedBattles
{
    /// <summary>The shared reader for the <c>RecordedBattles</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedBattles");

    /// <summary>Reads the match with fog of war off.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 10 battles.</para>
    /// <para>When to use: At the start of a recorded battle test.</para>
    /// <para>Expected outcome: 10 battles, the last of which has no beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedBattle> FogOff() => Read("fog-off");

    /// <summary>Reads the match with fog of war on.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies 10 battles.</para>
    /// <para>When to use: At the start of a recorded battle fog test.</para>
    /// <para>Expected outcome: 10 battles, the last of which has no beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<RecordedBattle> FogOn() => Read("fog-on");

    /// <summary>Reads one extract and wraps each case.</summary>
    /// <remarks>
    /// <para>Purpose: Splits each case into its match, turn, battle id and result.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The battles in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The manifest name of the extract.</param>
    private static List<RecordedBattle> Read(string name) =>
        [.. Files.Read(name).Select(entry => new RecordedBattle(entry.Args[0], entry.Args[1].GetInt32(), entry.Args[2].GetString()!, entry.Answer))];
}
