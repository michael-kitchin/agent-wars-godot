using System.Collections.Immutable;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the consultation exports of the running reference in <c>reference/ai-rules</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the tests four scripted matches, step by step, with the tables of the match file before and after each step.</para>
/// <para>When to use: Call <see cref="Match"/> with one of the <see cref="MatchNames"/>. The parsed matches are cached, because many tests read them.</para>
/// <para>Expected outcome: The first line of a file is the setup and the opening tables. Every later line is one step, whose changes are applied to the tables before it.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest or a change points at a row that is not there.</para>
/// </remarks>
internal static class ExportedAi
{
    /// <summary>The shared reader for the <c>ExportedAi</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place and checks each file against the manifest.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("ExportedAi");

    /// <summary>The names of the four exported matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run over every match.</para>
    /// <para>When to use: In a theory or a loop.</para>
    /// <para>Expected outcome: <c>europe</c>, <c>world</c>, <c>islands</c> and <c>with-human</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> MatchNames { get; } = ["europe", "world", "islands", "with-human"];

    /// <summary>The parsed matches by name.</summary>
    /// <remarks>
    /// <para>Purpose: Parses each match once, because each holds thousands of rows.</para>
    /// <para>When to use: By <see cref="Match"/>.</para>
    /// <para>Expected outcome: One lazy value for each of the <see cref="MatchNames"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableDictionary<string, Lazy<ExportedAiMatch>> Matches = MatchNames
        .ToImmutableDictionary(name => name, name => new Lazy<ExportedAiMatch>(() => Parse(name), LazyThreadSafetyMode.ExecutionAndPublication), StringComparer.Ordinal);

    /// <summary>The text lines of every prompt and reply, parsed once.</summary>
    /// <remarks>
    /// <para>Purpose: Holds each distinct line once, because the prompts of one match repeat most of their lines.</para>
    /// <para>When to use: By <see cref="Text"/>.</para>
    /// <para>Expected outcome: 13,816 lines, in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Lazy<ImmutableArray<string>> Lines = new(
        () => [.. Files.Read("lines").Select(entry => entry.Args.GetString() ?? string.Empty)],
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Returns one parsed match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test the setup and every step with its tables.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The same instance on every call.</para>
    /// </remarks>
    /// <param name="name">One of the <see cref="MatchNames"/>.</param>
    /// <exception cref="KeyNotFoundException">The name is not an exported match.</exception>
    public static ExportedAiMatch Match(string name) => Matches[name].Value;

    /// <summary>Joins a list of places in the line table into one text.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds a prompt, a request or a reply that the export stored as line places.</para>
    /// <para>When to use: On a <c>prompt</c> content, a <c>request</c> or an <c>added</c> content.</para>
    /// <para>Expected outcome: The lines joined with <c>\n</c>. A single number is one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="places">An array of places, or one place.</param>
    public static string Text(JsonElement places) => places.ValueKind == JsonValueKind.Number
        ? Lines.Value[places.GetInt32()]
        : string.Join('\n', places.EnumerateArray().Select(place => Lines.Value[place.GetInt32()]));

    /// <summary>Reads one match file and applies the changes of its steps.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the tables before and after every step.</para>
    /// <para>When to use: Once for each match, from <see cref="Matches"/>.</para>
    /// <para>Expected outcome: The match with its steps in file order.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a change names a row that the table does not have.</para>
    /// </remarks>
    /// <param name="name">The match file name.</param>
    private static ExportedAiMatch Parse(string name)
    {
        IReadOnlyList<GoldenCase> cases = Files.Read(name);
        JsonElement first = cases[0].Args;
        JsonElement setup = first.GetProperty("match");
        AiTables tables = new(first.GetProperty("opening").EnumerateObject()
            .ToImmutableDictionary(table => table.Name, table => table.Value.EnumerateArray().Select(row => row).ToImmutableArray(), StringComparer.Ordinal));
        ImmutableArray<ExportedAiStep>.Builder steps = ImmutableArray.CreateBuilder<ExportedAiStep>();
        foreach (GoldenCase entry in cases.Skip(1))
        {
            AiTables after = entry.Args.TryGetProperty("changes", out JsonElement changes) ? tables.Apply(changes, name) : tables;
            steps.Add(new ExportedAiStep(name, entry.Args.GetProperty("step").GetString() ?? string.Empty, entry.Args, tables, after));
            tables = after;
        }

        return new ExportedAiMatch(name, setup, steps.ToImmutable());
    }
}

/// <summary>One exported match.</summary>
/// <remarks>
/// <para>Purpose: Holds the setup of the match and its steps.</para>
/// <para>When to use: From <see cref="ExportedAi.Match"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The match name, such as <c>europe</c>.</param>
/// <param name="Setup">The map, homes, kinds, size, fog, levels, start month, seed and turns of the match.</param>
/// <param name="Steps">The steps in play order.</param>
internal sealed record ExportedAiMatch(string Name, JsonElement Setup, ImmutableArray<ExportedAiStep> Steps);

/// <summary>One step of an exported match.</summary>
/// <remarks>
/// <para>Purpose: Holds what the reference did, with the tables just before and just after it.</para>
/// <para>When to use: From <see cref="ExportedAiMatch.Steps"/>.</para>
/// <para>Expected outcome: <paramref name="Before"/> is the previous step's <paramref name="After"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Match">The match name.</param>
/// <param name="Kind">The step kind: <c>consult</c>, <c>gather</c>, <c>turn</c>, <c>losses</c> or <c>coup</c>.</param>
/// <param name="Json">The whole line of the step, as the reference wrote it.</param>
/// <param name="Before">The tables before the step.</param>
/// <param name="After">The tables after the step.</param>
internal sealed record ExportedAiStep(string Match, string Kind, JsonElement Json, AiTables Before, AiTables After);

/// <summary>The rows of every exported table, by table name, in the exported order.</summary>
/// <remarks>
/// <para>Purpose: Holds the part of the match file that a commander, a tool or a turn reads or changes.</para>
/// <para>When to use: From <see cref="ExportedAiStep"/>, or as the starting tables of a match.</para>
/// <para>Expected outcome: An immutable value. A table that did not change keeps its rows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The rows of each table, as the reference wrote them.</param>
internal sealed record AiTables(ImmutableDictionary<string, ImmutableArray<JsonElement>> Rows)
{
    /// <summary>Returns the rows of one table.</summary>
    /// <remarks>
    /// <para>Purpose: A table that the match never wrote is empty, not missing.</para>
    /// <para>When to use: Whenever a test reads a table by name.</para>
    /// <para>Expected outcome: The rows in the exported order, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="table">The table name.</param>
    public ImmutableArray<JsonElement> Of(string table) => Rows.TryGetValue(table, out ImmutableArray<JsonElement> rows) ? rows : [];

    /// <summary>Applies the changes of one step.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each changed table from its new row list, where a number is the place of an unchanged row in the table before and an object is a new row.</para>
    /// <para>When to use: While parsing a match.</para>
    /// <para>Expected outcome: The tables after the step. A table that is not in the changes is unchanged.</para>
    /// </remarks>
    /// <param name="changes">The <c>changes</c> object of a step.</param>
    /// <param name="match">The match name, for the error text.</param>
    /// <exception cref="InvalidDataException">A number points at a row that the table did not have.</exception>
    public AiTables Apply(JsonElement changes, string match)
    {
        ImmutableDictionary<string, ImmutableArray<JsonElement>> rows = Rows;
        foreach (JsonProperty table in changes.EnumerateObject())
        {
            ImmutableArray<JsonElement> before = Rows.TryGetValue(table.Name, out ImmutableArray<JsonElement> old) ? old : [];
            rows = rows.SetItem(table.Name, [.. table.Value.EnumerateArray().Select(row => row.ValueKind == JsonValueKind.Number
                ? Pick(before, row.GetInt32(), match, table.Name)
                : row)]);
        }

        return new AiTables(rows);
    }

    /// <summary>Takes an unchanged row from the table before.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a place that the table before did not have.</para>
    /// <para>When to use: By <see cref="Apply"/> for each number in a change.</para>
    /// <para>Expected outcome: The row at the place.</para>
    /// </remarks>
    /// <param name="before">The table before the step.</param>
    /// <param name="index">The place of the row.</param>
    /// <param name="match">The match name, for the error text.</param>
    /// <param name="table">The table name, for the error text.</param>
    /// <exception cref="InvalidDataException">The place is outside the table.</exception>
    private static JsonElement Pick(ImmutableArray<JsonElement> before, int index, string match, string table) =>
        index >= 0 && index < before.Length ? before[index] : throw new InvalidDataException($"{match}: {table} has no row {index} to keep.");
}
