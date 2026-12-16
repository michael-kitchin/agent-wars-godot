using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Talk;

/// <summary>Writes the situation message of a talk.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTalkSituationText</c> of the reference for the turn form.</para>
/// <para>When to use: When a talk request is built.</para>
/// <para>Expected outcome: The blocks of the situation, joined by blank lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkPromptText
{
    /// <summary>Writes the situation text.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the sides table, the standings, the agreements, the held fire, the last plan, the recent notes, the broadcasts and the message threads, in that order.</para>
    /// <para>When to use: Once for each talk.</para>
    /// <para>Expected outcome: The text. A block whose part is null or empty is left out.</para>
    /// <para>Exceptions: An argument null exception when the input is null.</para>
    /// </remarks>
    /// <param name="input">The prompt input.</param>
    public static string Situation(TalkPromptInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        GameLog.Trace("Writing the talk situation of turn {0}", input.TurnNumber);
        List<string> blocks = [Heading(input), $"## Sides\n{SidesTable(input.Sides)}"];
        if (!string.IsNullOrEmpty(input.StandingsText))
        {
            blocks.Add($"## Standings\n{input.StandingsText}");
        }

        if (input.Agreements is { } agreements)
        {
            string limits = string.IsNullOrEmpty(input.AgreementLimitsText) ? string.Empty : $"\n\n{input.AgreementLimitsText}";
            blocks.Add($"## Your agreements\n{AgreementLines.Format(agreements)}{limits}");
        }

        if (input.Battle is { TruceText: { Length: > 0 } truce } battle)
        {
            blocks.Add($"## {(battle.AgreementsShown ? "Agreements and last beat" : "Last beat")}\n{truce}");
        }

        if (!string.IsNullOrEmpty(input.HoldFireText))
        {
            blocks.Add($"## Holding automatic fire\n{input.HoldFireText}");
        }

        blocks.Add($"## Your last plan\n{input.LastStrategy ?? "(none yet)"}");
        string notes = input.RecentTurnsSection.Trim();
        if (notes.Length > 0)
        {
            blocks.Add(notes);
        }

        if (input.Broadcasts is not null)
        {
            blocks.Add(input.Broadcasts);
        }

        blocks.Add($"## Messages\n\n{SideMessageText.FormatThreads(input.Threads, input.Sides, 3)}");
        return string.Join("\n\n", blocks);
    }

    /// <summary>Writes the heading block, which names the beat and the opponent in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's talk says whom the commander fights and that it may write only to that side.</para>
    /// <para>When to use: By <see cref="Situation"/>.</para>
    /// <para>Expected outcome: The turn heading, with the battle lines when the input has a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The prompt input.</param>
    private static string Heading(TalkPromptInput input)
    {
        if (input.Battle is not { } battle)
        {
            return $"# Diplomacy: turn {input.TurnNumber}";
        }

        List<string> lines = [$"# Diplomacy: turn {input.TurnNumber}, battle beat {battle.BeatNumber}"];
        if (!string.IsNullOrEmpty(battle.OpponentLabel))
        {
            lines.Add($"You are fighting {battle.OpponentLabel} in this battle.");
        }

        if (!string.IsNullOrEmpty(battle.OpponentCode))
        {
            lines.Add($"During a battle you can write only to the side you are fighting, code {battle.OpponentCode}, and set your stance only toward that side.");
        }

        return string.Join('\n', lines);
    }

    /// <summary>Writes the table of the sides.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat first and the others in order, with their status, stance and, when any record exists, the record.</para>
    /// <para>When to use: By <see cref="Situation"/>.</para>
    /// <para>Expected outcome: A markdown table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The sides in roster order.</param>
    private static string SidesTable(IReadOnlyList<TalkSide> sides)
    {
        List<TalkSide> ordered = [.. sides.Where(side => side.IsOwn), .. sides.Where(side => !side.IsOwn)];
        bool showRecord = sides.Any(side => side.Record is not null);
        IEnumerable<string> rows = ordered.Select(side =>
        {
            string name = side.IsOwn ? $"{side.Label} (you)" : side.Label;
            string status = side.OutTurn is null ? "Active" : $"Out since turn {side.OutTurn}";
            string stance = side.Stance is not { } named
                ? (side.IsOwn ? "-" : "not set")
                : $"{StanceNames.Of(named)} ({SideMessageText.StanceScores(side.Trust, side.Threat)}): {side.StanceReason ?? string.Empty}";
            return $"| {name} | {side.Code} | {status} | {stance} |{(showRecord ? $" {side.Record ?? "-"} |" : string.Empty)}";
        });
        string header = showRecord ? "| Side | Code | Status | Your stance | Record |" : "| Side | Code | Status | Your stance |";
        string divider = showRecord ? "| --- | --- | --- | --- | --- |" : "| --- | --- | --- | --- |";
        return string.Join('\n', [header, divider, .. rows]);
    }
}
