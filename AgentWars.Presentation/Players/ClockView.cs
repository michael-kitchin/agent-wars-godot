namespace AgentWars.Presentation.Players;

/// <summary>The clock pill, worded.</summary>
/// <remarks>
/// <para>Purpose: What the top bar and the banners need to draw a clock.</para>
/// <para>When to use: Built by <see cref="ClockModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The kind in words: Turn, Beat or Offer.</param>
/// <param name="Text">The time left as minutes and seconds.</param>
/// <param name="Fraction">The share of the time that is left, from 0 to 1.</param>
/// <param name="Urgent">Whether 15 seconds or fewer are left while it runs.</param>
/// <param name="Paused">Whether the clock is stopped.</param>
/// <param name="Tip">The tip of the pill.</param>
public sealed record ClockView(string Label, string Text, double Fraction, bool Urgent, bool Paused, string Tip);
