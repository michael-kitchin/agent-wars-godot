using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Talk;

/// <summary>The lines that list a seat's agreements in a prompt.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementPromptLines.ts</c> of the reference: one line for each agreement, with its kind, turns, standing, intent, terms, zone, third side, last decision and the evidence of the record since it began.</para>
/// <para>When to use: By the Messages section of the orders prompt and by the talk prompt.</para>
/// <para>Expected outcome: A text of one bullet for each agreement, or a bullet that says there is none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLines
{
    /// <summary>Formats the agreements of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatSideAgreementLines</c>.</para>
    /// <para>When to use: By the sections that list agreements.</para>
    /// <para>Expected outcome: The lines, joined with a newline. An empty list gives "- None.".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="views">The agreements, in the order to show.</param>
    public static string Format(IReadOnlyList<AgreementView> views)
    {
        ArgumentNullException.ThrowIfNull(views);
        GameLog.Trace("Formatting {0} agreement lines", views.Count);
        return views.Count == 0 ? "- None." : string.Join('\n', views.Select(Line));
    }

    /// <summary>Replaces the double quotes of a text with single ones.</summary>
    /// <remarks>
    /// <para>Purpose: The text sits between double quotes in the line.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The same text with no double quote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static string SingleQuoted(string text) => text.Replace('"', '\'');

    /// <summary>Adds the turn on which an agreement closed, when it is known.</summary>
    /// <remarks>
    /// <para>Purpose: Writes "on turn N" after a closing word.</para>
    /// <para>When to use: By <see cref="StandingText"/>.</para>
    /// <para>Expected outcome: The text, with the turn when there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="closedTurn">The turn on which the agreement closed.</param>
    private static string WithClosedTurn(string text, int? closedTurn) => closedTurn is { } turn ? $"{text} on turn {turn}" : text;

    /// <summary>Writes the standing of an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether the agreement is active, expired, lapsed, ended or broken, and by whom.</para>
    /// <para>When to use: By <see cref="Line"/>.</para>
    /// <para>Expected outcome: The phrase of the reference, with the end turn, the counterpart's code or the closing turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The agreement.</param>
    private static string StandingText(AgreementView view) => view.Standing switch
    {
        AgreementStanding.Expired => $"expired after turn {view.EndTurn}",
        AgreementStanding.Lapsed => $"lapsed because {view.CounterpartCode} is out of the match",
        AgreementStanding.Ended when view.GameCloseCause is { } cause && view.ClosedTurn is { } turn => $"ended by the game on turn {turn} {(cause == AgreementCloseCause.Replaced ? "because a newer agreement with this side replaced it" : "because the match no longer allows it")}",
        AgreementStanding.Ended => WithClosedTurn("ended", view.ClosedTurn),
        AgreementStanding.BrokenByThem => WithClosedTurn($"broken by {view.CounterpartCode}", view.ClosedTurn),
        AgreementStanding.BrokenByMe => WithClosedTurn("broken by you", view.ClosedTurn),
        _ => AgreementNames.Of(view.Standing),
    };

    /// <summary>Formats one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatSideAgreementLine</c>.</para>
    /// <para>When to use: By <see cref="Format"/>.</para>
    /// <para>Expected outcome: The bullet, followed by the evidence on a line of its own when there is one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The agreement.</param>
    private static string Line(AgreementView view)
    {
        List<string> parts =
        [
            $"- Agreement {view.Id} with {view.CounterpartLabel} ({view.CounterpartCode}): {AgreementNames.Of(view.Kind)}, turns {view.StartTurn} to {view.EndTurn}, {StandingText(view)}.",
            $"Your intent: {AgreementNames.Of(view.Intent)}.",
            $"Terms: \"{SingleQuoted(view.Terms)}\"",
        ];
        if (!view.ZoneCodes.IsDefaultOrEmpty)
        {
            parts.Add($"Zone: {string.Join(", ", view.ZoneCodes)}.");
        }

        if (view.AgainstCode is not null)
        {
            parts.Add($"Against: {view.AgainstLabel} ({view.AgainstCode}).");
        }

        if (view.Decision is { } decision)
        {
            string name = AgreementNames.Of(decision);
            parts.Add(string.IsNullOrEmpty(view.DecisionReason)
                ? $"Your decision on turn {view.DecisionTurn}: {name}."
                : $"Your decision on turn {view.DecisionTurn}: {name}, \"{SingleQuoted(view.DecisionReason)}\"");
        }

        string line = string.Join(' ', parts);
        return view.Evidence is { } evidence ? $"{line}\n  {evidence}" : line;
    }
}
