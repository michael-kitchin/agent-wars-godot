using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>What one commander said in one turn, ready to draw in Reports.</summary>
/// <remarks>
/// <para>Purpose: Electron's `messageReportBody`: the sender, the broadcast, one line for each message in side order, and the strategy note, with side codes shown as names. The entry keeps the names in use when it was filed.</para>
/// <para>When to use: By <see cref="Reports.ReportLog.FileSpeech"/>, and by the Reports tab to draw it.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sender">The commander's side.</param>
/// <param name="SenderName">The side's name when it was filed.</param>
/// <param name="Broadcast">The broadcast with codes replaced, or null.</param>
/// <param name="BroadcastOriginal">The broadcast as written, or null.</param>
/// <param name="Lines">The lines in side order.</param>
public sealed record SpeechReport(SeatId Sender, string SenderName, string? Broadcast, string? BroadcastOriginal, ImmutableArray<SpeechLine> Lines)
{
    /// <summary>The label of the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: The reference calls the viewer's own side `You`.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: `You`.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string YouLabel = "You";

    /// <summary>The strategy note with codes replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Shown muted after the lines.</para>
    /// <para>When to use: By the Reports tab.</para>
    /// <para>Expected outcome: Null when the commander wrote none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Strategy { get; init; }

    /// <summary>The strategy note as written.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip of a text in which a code was replaced.</para>
    /// <para>When to use: By the Reports tab.</para>
    /// <para>Expected outcome: Null when the commander wrote none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? StrategyOriginal { get; init; }

    /// <summary>Makes the report of a dispatch.</summary>
    /// <remarks>
    /// <para>Purpose: The lines are in side order, a line with no text is left out, and every text is replaced through <see cref="SideCodeText"/>. Nothing is cut.</para>
    /// <para>When to use: When a commander's words arrive.</para>
    /// <para>Expected outcome: A report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dispatch">What the commander said.</param>
    /// <param name="nameOf">The name of a side.</param>
    /// <param name="codes">The table that turns side codes into names.</param>
    /// <param name="viewer">The side that looks at the log, or null for an observer.</param>
    /// <returns>The report.</returns>
    public static SpeechReport Build(CommanderDispatch dispatch, Func<SeatId, string> nameOf, IReadOnlyDictionary<string, string> codes, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        ArgumentNullException.ThrowIfNull(nameOf);
        ArgumentNullException.ThrowIfNull(codes);
        ImmutableArray<SpeechLine> lines = [.. dispatch.Lines.Where(line => line.Text.Trim().Length > 0).OrderBy(line => line.To.Number).Select(line => new SpeechLine(line.To, viewer == line.To ? YouLabel : nameOf(line.To), SideCodeText.Replace(line.Text, codes), line.Text))];
        return new SpeechReport(dispatch.Seat, nameOf(dispatch.Seat), dispatch.Broadcast is { } broadcast ? SideCodeText.Replace(broadcast, codes) : null, dispatch.Broadcast, lines)
        {
            Strategy = dispatch.Strategy is { } strategy ? SideCodeText.Replace(strategy, codes) : null,
            StrategyOriginal = dispatch.Strategy,
        };
    }

    /// <summary>Writes the report as plain text.</summary>
    /// <remarks>
    /// <para>Purpose: Tests, copying and the check that an update changed something read it.</para>
    /// <para>When to use: When the text of an entry is needed.</para>
    /// <para>Expected outcome: The sender, the broadcast, the lines and the strategy note, one to a line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The text.</returns>
    public string AsText()
    {
        List<string> rows = [SenderName];
        if (Broadcast is not null)
        {
            rows.Add(MessageSections.BroadcastIcon + " " + Broadcast);
        }

        rows.AddRange(Lines.Select(line => "To " + line.Label + ": " + line.Text));
        if (Strategy is not null)
        {
            rows.Add("Strategy: " + Strategy);
        }

        return string.Join('\n', rows);
    }
}
