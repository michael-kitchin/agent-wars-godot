using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the agreement facts of the two recorded matches in <c>reference/recordings/agreements</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests which agreements the commanders held at each recorded state, with no message, term, reason or number.</para>
/// <para>When to use: Call <see cref="States"/> once in a test class, or <see cref="AtConsultation"/> for the state that the orders prompts of a turn were written from.</para>
/// <para>Expected outcome: One case for each recorded state, in order. Argument <c>turn</c> is the turn number. The answer is a list of agreements with <c>kind</c>, <c>seat</c>, <c>counterpart</c>, <c>startTurn</c>, <c>endTurn</c> and <c>status</c>.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest.</para>
/// </remarks>
public static class RecordedAgreements
{
    /// <summary>The names of the two recorded matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run over both files.</para>
    /// <para>When to use: In a theory or a loop.</para>
    /// <para>Expected outcome: <c>fog-off</c> and <c>fog-on</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> MatchNames { get; } = ["fog-off", "fog-on"];

    /// <summary>The shared reader for the <c>RecordedAgreements</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place.</para>
    /// <para>When to use: By <see cref="States"/>.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedAgreements");

    /// <summary>Reads every recorded state of one match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the agreements held at the start of each recorded state.</para>
    /// <para>When to use: At the start of an agreement test.</para>
    /// <para>Expected outcome: 24 cases for <c>fog-off</c> and 23 for <c>fog-on</c>. Most turns have two: one at the start and one after the talks.</para>
    /// </remarks>
    /// <param name="match">One of the <see cref="MatchNames"/>.</param>
    /// <exception cref="KeyNotFoundException">The name is not a recorded match.</exception>
    public static IReadOnlyList<GoldenCase> States(string match) => Files.Read(match);

    /// <summary>Returns the agreements that the orders prompts of one turn were written from.</summary>
    /// <remarks>
    /// <para>Purpose: The orders prompts were written after the talks, so the last state of the turn is the one that counts.</para>
    /// <para>When to use: When a test compares a recorded briefing with the agreements of its turn.</para>
    /// <para>Expected outcome: The agreement list of the last recorded state of the turn.</para>
    /// </remarks>
    /// <param name="match">One of the <see cref="MatchNames"/>.</param>
    /// <param name="turn">The turn number.</param>
    /// <exception cref="InvalidOperationException">The match has no state for the turn.</exception>
    public static JsonElement AtConsultation(string match, int turn) => States(match)
        .Last(state => state.Args.GetProperty("turn").GetInt32() == turn).Answer;
}
