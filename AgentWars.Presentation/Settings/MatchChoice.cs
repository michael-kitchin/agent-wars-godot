namespace AgentWars.Presentation.Settings;

/// <summary>One entry of a list on the Match tab.</summary>
/// <remarks>
/// <para>Purpose: Carries the words of an entry, the value that choosing it sets, and whether it may be chosen.</para>
/// <para>When to use: In the choices of a <see cref="MatchTabRow"/>.</para>
/// <para>Expected outcome: An immutable value. A turn limit before the current turn is listed but not enabled, as in the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The words of the entry.</param>
/// <param name="Value">The value that choosing it sets, as <see cref="MatchOptionsDraft.Value"/> reads it.</param>
/// <param name="Enabled">Whether it may be chosen.</param>
public sealed record MatchChoice(string Label, int Value, bool Enabled = true);
