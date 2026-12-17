using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Consultations;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles.Briefing;

/// <summary>Replays the briefing of every recorded battle consultation.</summary>
/// <remarks>
/// <para>Purpose: Proves that the battle briefing equals the reference's, from the unit status to the active callbacks, for every consultation of the four recorded matches.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Each briefing equals the recorded one as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedBattleBriefingTests
{
    /// <summary>Compares every briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state before each consultation, takes the recorded user message, cuts the briefing out of it and compares the text.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No differences, over at least twenty consultations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedBriefingEqualsTheReferences()
    {
        List<string> differences = [];
        int briefings = 0;
        foreach (string name in ExportedBattleAi.MatchNames)
        {
            ExportedAiMatch match = ExportedBattleAi.Match(name);
            (GameMap map, MatchState start) = CombatStates.Start(match.Setup, match.Setup.GetProperty("seed").GetUInt32());
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "consult"))
            {
                MatchState state = AiStates.Build(map, start, names, step.Before);
                using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(step.Before.Of("game_config").First(row => AiStates.Text(row, "key") == "tactical_battle_snapshot_json_v1").GetProperty("value").GetString() ?? string.Empty);
                Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                var workspace = new ConsultWorkspace(map, state with { Battle = battle }, seat);
                string wanted = BriefingOf(step);
                string mine = BattleBriefingFormatter.Format(workspace, NotesOf(step, seatName, battle, state, names), OffersTools(step));
                briefings++;
                if (!string.Equals(mine, wanted, StringComparison.Ordinal))
                {
                    differences.Add($"{name} {seatName} beat {battle.Beat}: {FirstDifference(wanted, mine)}");
                }
            }
        }

        Assert.True(briefings >= 20, $"Only {briefings} briefings were compared.");
        Assert.True(differences.Count == 0, $"{differences.Count} of {briefings} differ. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Tells whether the consultation's model was offered tools.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing names get_map only when the tool is offered, and a model whose recorded parameters leave out <c>tools</c> was offered none.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: True when the parameters are not recorded or hold <c>tools</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The recorded consultation.</param>
    private static bool OffersTools(ExportedAiStep step) =>
        !step.Json.TryGetProperty("parameters", out JsonElement parameters) || parameters.ValueKind != JsonValueKind.Array
        || parameters.EnumerateArray().Any(name => name.GetString() == "tools");

    /// <summary>Cuts the briefing out of the recorded situation message.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing runs from its heading to the end of the Active Callbacks table, where the next second-level section starts.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The recorded briefing text.</para>
    /// <para>Exceptions: Fails when the recorded message holds no briefing.</para>
    /// </remarks>
    /// <param name="step">The recorded consultation.</param>
    private static string BriefingOf(ExportedAiStep step)
    {
        JsonElement message = step.Json.GetProperty("prompt").EnumerateArray().Last(entry => entry[0].GetString() == "user");
        string text = ExportedBattleAi.Text(message[1]);
        int start = text.IndexOf("# Commander's Briefing", StringComparison.Ordinal);
        int callbacks = text.IndexOf("\n\n## Active Callbacks", start, StringComparison.Ordinal);
        Assert.True(start >= 0 && callbacks > start, "The recorded message holds no briefing.");
        int next = text.IndexOf("\n\n## ", callbacks + 4, StringComparison.Ordinal);
        return next < 0 ? text[start..] : text[start..next];
    }

    /// <summary>Reads the beat notes the seat had written in this battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads them from its turn notes with the scope <c>tactical</c>, and the port is given them.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: One note for each stored row of the seat and the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The recorded consultation.</param>
    /// <param name="seatName">The seat's name in the file.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="state">The state the port built, whose seats the export's names are swapped for.</param>
    /// <param name="names">The export's seat names.</param>
    internal static List<BattleBeatNote> NotesOf(ExportedAiStep step, string seatName, Battle battle, MatchState state, string[] names) =>
        [.. step.Before.Of("turn_notes_history")
            .Where(row => AiStates.Text(row, "seat_id") == seatName && AiStates.OptionalText(row, "scope") == "tactical" && AiStates.OptionalText(row, "battle_id") == battle.Id.ToString())
            .Select(row => new BattleBeatNote(
                AiStates.Number(row, "turn_number"),
                AiStates.OptionalText(row, "strategy_text"),
                LossSummaryJson.Read(PortNames(state, names, AiStates.OptionalText(row, "own_loss_json")), TacticalLossIds.ParseText),
                LossSummaryJson.Read(PortNames(state, names, AiStates.OptionalText(row, "enemy_loss_json")), TacticalLossIds.ParseText)))];

    /// <summary>Swaps the export's seat names in a stored loss text for the port's.</summary>
    /// <remarks>
    /// <para>Purpose: The recorded loss texts name sides by the export's seat names, and the port stores its own seat ids.</para>
    /// <para>When to use: By <see cref="NotesOf"/>.</para>
    /// <para>Expected outcome: The text with each quoted seat name replaced, or null for no text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state the port built.</param>
    /// <param name="names">The export's seat names.</param>
    /// <param name="json">The stored text.</param>
    private static string? PortNames(MatchState state, string[] names, string? json) =>
        json is null
            ? null
            : Regex.Replace(json, "\"(" + string.Join('|', names.Select(Regex.Escape)) + ")\"", match => $"\"{StoredText.Of(Owner.Of(state.Seats[Array.IndexOf(names, match.Groups[1].Value)].Id))}\"");

    /// <summary>Describes where two texts first differ.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a failure readable.</para>
    /// <para>When to use: By the test, on a difference.</para>
    /// <para>Expected outcome: The line number and both lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The recorded text.</param>
    /// <param name="mine">The port's text.</param>
    private static string FirstDifference(string wanted, string mine)
    {
        string[] left = wanted.Split('\n');
        string[] right = mine.Split('\n');
        for (int line = 0; line < Math.Max(left.Length, right.Length); line++)
        {
            string a = line < left.Length ? left[line] : "<end>";
            string b = line < right.Length ? right[line] : "<end>";
            if (!string.Equals(a, b, StringComparison.Ordinal))
            {
                return $"line {line + 1}: wanted [{Cut(a)}] got [{Cut(b)}]";
            }
        }

        return "none";
    }

    /// <summary>Shortens a long line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a failure message short.</para>
    /// <para>When to use: By <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: The line, cut at three hundred characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    private static string Cut(string line) => line.Length <= 700 ? line : line[..700] + "...";
}
