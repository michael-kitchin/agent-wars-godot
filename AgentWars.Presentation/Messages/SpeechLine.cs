using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>One message line of a commander, ready to draw in Reports.</summary>
/// <remarks>
/// <para>Purpose: Electron's `To {name}: {text}` line, with the side codes already replaced by names and the original kept for the tooltip.</para>
/// <para>When to use: In <see cref="SpeechReport"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="To">The recipient.</param>
/// <param name="Label">`You` for the viewer, otherwise the recipient's name.</param>
/// <param name="Text">The text with side codes replaced.</param>
/// <param name="Original">The text as the commander wrote it.</param>
public sealed record SpeechLine(SeatId To, string Label, string Text, string Original)
{
    /// <summary>Whether the recipient is the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Electron draws no flag for `You`.</para>
    /// <para>When to use: By the Reports tab.</para>
    /// <para>Expected outcome: True when the label is `You`.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsYou => string.Equals(Label, SpeechReport.YouLabel, StringComparison.Ordinal);
}
