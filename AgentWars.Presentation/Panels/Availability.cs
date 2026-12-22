namespace AgentWars.Presentation.Panels;

/// <summary>Says whether a control may be used now, and what its tip says.</summary>
/// <remarks>
/// <para>Purpose: Keeps a control's state and its tip together, because a disabled control's tip is the reason.</para>
/// <para>When to use: By the rules for Save game, Load game and Playback.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Enabled">Whether the control may be used.</param>
/// <param name="Tip">The tip: what the control does, or why it is disabled.</param>
public sealed record Availability(bool Enabled, string Tip);
