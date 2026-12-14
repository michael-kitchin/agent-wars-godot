namespace AgentWars.Core.Diplomacy;

/// <summary>The match options that may change during a match.</summary>
/// <remarks>
/// <para>Purpose: Ports the message and agreement part of <c>MatchOptionsUpdate</c>. The two options fixed at the start (knocked-out seats may message, direct messages are revealed to watchers) are not here, so no caller can change them.</para>
/// <para>When to use: As the argument of <see cref="DiplomacyOptionChange.Apply"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AiMessages">Whether AI seats write to each other.</param>
/// <param name="Agreements">What each kind of agreement allows.</param>
public sealed record DiplomacyChoice(bool AiMessages, AgreementOptions Agreements);
