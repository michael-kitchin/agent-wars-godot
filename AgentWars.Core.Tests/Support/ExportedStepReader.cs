using System.Collections.Immutable;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the step files of one exported folder, where each file is a scripted match.</summary>
/// <remarks>
/// <para>Purpose: Shares the reading of <c>reference/ai-rules</c> and <c>reference/talk-rules</c>, which have the same format.</para>
/// <para>When to use: Make one for a folder and its match names, in a static field. The parsed matches are cached, because many tests read them.</para>
/// <para>Expected outcome: The first line of a file is the setup and the opening tables. Every later line is one step, whose changes are applied to the tables before it.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when a file differs from its manifest or a change points at a row that is not there.</para>
/// </remarks>
internal sealed class ExportedStepReader
{
    /// <summary>The reader of the folder's files and manifest.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each file against the manifest.</para>
    /// <para>When to use: By <see cref="Parse"/> and the line table.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GoldenFile _files;

    private readonly string _prefix;

    /// <summary>The parsed matches by name.</summary>
    /// <remarks>
    /// <para>Purpose: Parses each match once, because each holds thousands of rows.</para>
    /// <para>When to use: By <see cref="Match"/>.</para>
    /// <para>Expected outcome: One lazy value for each match name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableDictionary<string, Lazy<ExportedAiMatch>> _matches;

    /// <summary>The text lines of every prompt and reply, parsed once.</summary>
    /// <remarks>
    /// <para>Purpose: Holds each distinct line once, because the prompts of one match repeat most of their lines.</para>
    /// <para>When to use: By <see cref="Text"/>.</para>
    /// <para>Expected outcome: The lines in file order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lazy<ImmutableArray<string>> _lines;

    /// <summary>Makes a reader for one exported folder.</summary>
    /// <remarks>
    /// <para>Purpose: Points the reader at a folder and names its match files.</para>
    /// <para>When to use: Once for each folder, in a static field.</para>
    /// <para>Expected outcome: A reader that has not touched the disk yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folderName">The folder name that the test project's link gives.</param>
    /// <param name="matchNames">The names of the match files, without the <c>lines</c> file.</param>
    public ExportedStepReader(string folderName, IReadOnlyList<string> matchNames, string prefix = "")
    {
        _files = new GoldenFile(folderName);
        _prefix = prefix;
        MatchNames = [.. matchNames.Select(name => prefix + name)];
        _matches = MatchNames.ToImmutableDictionary(
            name => name,
            name => new Lazy<ExportedAiMatch>(() => Parse(name), LazyThreadSafetyMode.ExecutionAndPublication),
            StringComparer.Ordinal);
        _lines = new Lazy<ImmutableArray<string>>(
            () => [.. _files.Read("lines").Select(entry => entry.Args.GetString() ?? string.Empty)],
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>The names of the exported matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run over every match.</para>
    /// <para>When to use: In a theory or a loop.</para>
    /// <para>Expected outcome: The names given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> MatchNames { get; }

    /// <summary>Returns one parsed match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test the setup and every step with its tables.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The same instance on every call.</para>
    /// </remarks>
    /// <param name="name">One of the <see cref="MatchNames"/>.</param>
    /// <exception cref="KeyNotFoundException">The name is not an exported match.</exception>
    public ExportedAiMatch Match(string name) => _matches[name].Value;

    /// <summary>Joins a list of places in the line table into one text.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds a prompt, a request or a reply that the export stored as line places.</para>
    /// <para>When to use: On a <c>prompt</c> content, a <c>request</c> or an <c>added</c> content.</para>
    /// <para>Expected outcome: The lines joined with <c>\n</c>. A single number is one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="places">An array of places, or one place.</param>
    public string Text(JsonElement places) => places.ValueKind == JsonValueKind.Number
        ? _lines.Value[places.GetInt32()]
        : string.Join('\n', places.EnumerateArray().Select(place => _lines.Value[place.GetInt32()]));

    /// <summary>Reads one match file and applies the changes of its steps.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the tables before and after every step.</para>
    /// <para>When to use: Once for each match, from the lazy values.</para>
    /// <para>Expected outcome: The match with its steps in file order.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when a change names a row that the table does not have.</para>
    /// </remarks>
    /// <param name="name">The match file name.</param>
    private ExportedAiMatch Parse(string name)
    {
        IReadOnlyList<GoldenCase> cases = _files.Read(name[_prefix.Length..]);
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
