using AgentWars.Core.Seats;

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
