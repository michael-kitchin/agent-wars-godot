namespace AgentWars.Presentation.Players;

/// <summary>One button of the Players tab's host area.</summary>
/// <remarks>
/// <para>Purpose: Its label and whether it works, with a tip when it does not.</para>
/// <para>When to use: In a <see cref="PlayersTabView"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Which button.</param>
/// <param name="Label">Its label.</param>
/// <param name="Enabled">Whether it works.</param>
/// <param name="Tip">Its tip, which says why it is disabled when it is.</param>
public sealed record PlayersControl(PlayersControlKind Kind, string Label, bool Enabled, string Tip);
