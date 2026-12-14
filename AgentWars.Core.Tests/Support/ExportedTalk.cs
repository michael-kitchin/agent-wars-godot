using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the talk exports of the running reference in <c>reference/talk-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests four scripted matches in which commanders talk, step by step, with the tables of the match file before and after each step.</para>
/// <para>When to use: Call <see cref="Match"/> with one of the <see cref="MatchNames"/>. The parsed matches are cached, because many tests read them. The steps have the shape of <see cref="ExportedAi"/>, with the kinds <c>options</c>, <c>talk</c>, <c>consult</c>, <c>gather</c>, <c>drafts</c>, <c>send</c>, <c>losses</c>, <c>coup</c> and <c>turn</c>.</para>
/// <para>Expected outcome: The first line of a file is the setup and the opening tables. Every later line is one step, whose changes are applied to the tables before it.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest or a change points at a row that is not there.</para>
/// </remarks>
internal static class ExportedTalk
{
    /// <summary>The shared reader for the <c>ExportedTalk</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name and the match names in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader that parses each match once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ExportedStepReader Reader = new("ExportedTalk", ["concert", "player", "fall", "duel"]);

    /// <summary>The names of the four exported matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run over every match.</para>
    /// <para>When to use: In a theory or a loop.</para>
    /// <para>Expected outcome: <c>concert</c>, <c>player</c>, <c>fall</c> and <c>duel</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> MatchNames => Reader.MatchNames;

    /// <summary>Returns one parsed match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test the setup and every step with its tables.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The same instance on every call.</para>
    /// </remarks>
    /// <param name="name">One of the <see cref="MatchNames"/>.</param>
    /// <exception cref="KeyNotFoundException">The name is not an exported match.</exception>
    public static ExportedAiMatch Match(string name) => Reader.Match(name);

    /// <summary>Joins a list of places in the line table into one text.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds a prompt, a request or a reply that the export stored as line places.</para>
    /// <para>When to use: On a <c>prompt</c> content, a <c>request</c> or an <c>added</c> content.</para>
    /// <para>Expected outcome: The lines joined with <c>\n</c>. A single number is one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="places">An array of places, or one place.</param>
    public static string Text(JsonElement places) => Reader.Text(places);
}
