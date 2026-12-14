using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Tests.Recordings.Support;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.RecordedReplay.Support;

/// <summary>The committed extract of the two recorded matches, and a recording file rebuilt from it.</summary>
/// <remarks>
/// <para>Purpose: Lets the tests of the replay run on real game facts with no private data. The extract holds the snapshots and results that a replay reads, cut to game facts, and the expected units, territory and infrastructure of each turn.</para>
/// <para>When to use: By the replay tests of the core and the presentation. It uses only public members of the core.</para>
/// <para>Expected outcome: <see cref="Write"/> makes a file that <c>MatchRecording</c> opens like the original.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayExtract
{
    /// <summary>The extract files, which the project copies next to the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Reads and checks the files against the manifest.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: A reader of the folder <c>RecordedReplay</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("RecordedReplay");

    /// <summary>Gets the names of the two matches.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test run on both.</para>
    /// <para>When to use: By theories.</para>
    /// <para>Expected outcome: <c>fog-off</c> and <c>fog-on</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string[] Names => ["fog-off", "fog-on"];

    /// <summary>Reads every line of one match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests the lines in file order.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The cases, whose first argument is <c>view</c>, <c>resolution</c> or <c>expected</c>, then the turn and the position.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the file does not match its manifest.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    public static IReadOnlyList<GoldenCase> Lines(string name) => Files.Read(name);

    /// <summary>Gets the first line of a kind and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the expected tables of a turn.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The result of the first case of the kind on the turn.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is none.</para>
    /// </remarks>
    /// <param name="lines">The lines of the match.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="turn">The turn.</param>
    public static JsonElement First(IReadOnlyList<GoldenCase> lines, string kind, int turn) =>
        lines.First(line => line.Text(0) == kind && line.Number(1) == turn).Answer;

    /// <summary>Rebuilds a recording file from the extract.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the snapshots and results in their original order with <see cref="RecordingBuilder"/>. The samples for the screenshots change the last snapshot or damage one turn.</para>
    /// <para>When to use: By the tests that open a recording.</para>
    /// <para>Expected outcome: The path of the new file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match name.</param>
    /// <param name="folder">The folder to write into.</param>
    /// <param name="changeLastView">Changes the newest snapshot of the last turn, or null.</param>
    /// <param name="damagedTurn">A turn whose snapshots are replaced by bytes that do not unpack, or null.</param>
    /// <param name="fileName">The name of the file without extension, which is the match name when null.</param>
    public static string Write(string name, string folder, Action<JsonObject>? changeLastView = null, int? damagedTurn = null, string? fileName = null)
    {
        var builder = new RecordingBuilder();
        IReadOnlyList<GoldenCase> lines = Lines(name);
        int lastView = lines.ToList().FindLastIndex(line => line.Text(0) == "view");
        for (int index = 0; index < lines.Count; index++)
        {
            GoldenCase line = lines[index];
            switch (line.Text(0))
            {
                case "view" when line.Number(1) == damagedTurn:
                    builder.AddRow("view_snapshot", "strategic", line.Number(1), "engine", new byte[] { 9, 8, 7, 6, 5, 4, 3 });
                    break;
                case "view" when index == lastView && changeLastView is not null:
                    var node = (JsonObject)JsonNode.Parse(line.Answer.GetRawText())!;
                    changeLastView(node);
                    builder.AddSnapshot(line.Number(1), node);
                    break;
                case "view":
                    builder.AddSnapshot(line.Number(1), line.Answer);
                    break;
                case "resolution":
                    builder.AddResult(line.Number(1), line.Answer);
                    break;
            }
        }

        return builder.Write(folder, fileName ?? name);
    }
}
