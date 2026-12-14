namespace AgentWars.Core.Diplomacy;

/// <summary>What the contract paragraph about holding automatic fire may say.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>HoldAutomaticFireAgainstWording</c> of the reference: whether a listing may keep an agreement or a promise, and which section shows the stored list.</para>
/// <para>When to use: From <see cref="DiplomacyGates.HoldFireWording"/>.</para>
/// <para>Expected outcome: Two flags, read once for each contract.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MessagesSectionShown">Whether the stored list is shown in the Messages section, not the Side Records section.</param>
/// <param name="PromisesAllowed">Whether a listing may keep an agreement or a promise to hold fire.</param>
public sealed record HoldFireWording(bool MessagesSectionShown, bool PromisesAllowed);
