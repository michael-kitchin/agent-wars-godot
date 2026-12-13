namespace AgentWars.Core.Losses;

/// <summary>The loss note of a tactical battle.</summary>
/// <remarks>
/// <para>Purpose: The reference keeps a loss note for each strategic battle of a seat, apart from the notes of the turn.</para>
/// <para>When to use: In the window of losses that a commander is shown.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn of the battle.</param>
/// <param name="OwnLossJson">The seat's own losses as JSON, or null.</param>
/// <param name="OtherLossJson">The other sides' losses as JSON, or null.</param>
public sealed record BattleLossRow(int TurnNumber, string? OwnLossJson, string? OtherLossJson);
