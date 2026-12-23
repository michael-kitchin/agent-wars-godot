using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Tooltips;

/// <summary>One run of text in a tip.</summary>
/// <remarks>
/// <para>Purpose: A tip is lines of runs, so a bold name, a muted detail and a flag can sit on one line.</para>
/// <para>When to use: Build with <see cref="TipText"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The words.</param>
/// <param name="Style">How they are drawn.</param>
/// <param name="FlagCode">The code of a flag to draw before the words, or null.</param>
/// <param name="Icon">A small picture to draw before the words, or <see cref="TipIcon.None"/>.</param>
/// <param name="Seat">The seat whose numbered flag to draw before the words, or null.</param>
public sealed record TipRun(string Text, TipRunStyle Style = TipRunStyle.Plain, string? FlagCode = null, TipIcon Icon = TipIcon.None, SeatId? Seat = null);
