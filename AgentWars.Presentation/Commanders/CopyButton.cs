namespace AgentWars.Presentation.Commanders;

/// <summary>What the copy button of a commander popover shows.</summary>
/// <remarks>
/// <para>Purpose: Its text, whether it can be pressed, and where it copies from.</para>
/// <para>When to use: By the popover, from <see cref="CommanderCopy.ButtonFor"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The button's text, such as "Copy from Last Game (Opponent 1)".</param>
/// <param name="Disabled">Whether it is disabled.</param>
/// <param name="Source">Where it copies from.</param>
public sealed record CopyButton(string Label, bool Disabled, CopySource Source);
