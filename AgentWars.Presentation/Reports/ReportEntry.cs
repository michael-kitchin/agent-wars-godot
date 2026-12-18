using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Reports;

/// <summary>One report filed in the log.</summary>
/// <remarks>
/// <para>Purpose: What the Reports tab lists: when, what kind, and what it said.</para>
/// <para>When to use: In <see cref="ReportLog"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The filing number, which grows by one for each entry.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Tag">When it was filed, such as T7, or empty.</param>
/// <param name="Body">What it said.</param>
/// <param name="Sender">The seat that wrote a message, or null.</param>
public sealed record ReportEntry(int Number, ReportKind Kind, string Tag, ReportText Body, SeatId? Sender = null)
{
    /// <summary>What a commander said, for a Message entry.</summary>
    /// <remarks>
    /// <para>Purpose: The Reports tab draws it with the sender's flag, the broadcast, the lines and the strategy note.</para>
    /// <para>When to use: By the Reports tab.</para>
    /// <para>Expected outcome: Null for a turn report and a notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SpeechReport? Speech { get; init; }

    /// <summary>The key of the battle part that a message entry belongs to, or null for a turn's entry.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's lines of a battle's beat are an entry of their own, apart from the turn's.</para>
    /// <para>When to use: By <see cref="ReportLog.FileSpeech"/> when it looks for an entry to replace.</para>
    /// <para>Expected outcome: Null for a turn's entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? BattlePart { get; init; }

    /// <summary>The commander's model, as the entry was filed.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows it at the right of a Message entry.</para>
    /// <para>When to use: By the Reports tab.</para>
    /// <para>Expected outcome: Null when the commander has no model or the entry is not a Message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>The turn the words belong to.</summary>
    /// <remarks>
    /// <para>Purpose: An update of the same commander and turn replaces the entry instead of adding one.</para>
    /// <para>When to use: By <see cref="ReportLog.FileSpeech"/>.</para>
    /// <para>Expected outcome: Null for entries that are not Messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Turn { get; init; }

    /// <summary>The label of the kind.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's kind labels.</para>
    /// <para>When to use: In the head of the entry.</para>
    /// <para>Expected outcome: Turn report, Message or Notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Label => Kind switch
    {
        ReportKind.Turn => "Turn report",
        ReportKind.Message => "Message",
        _ => "Notice",
    };
}
