namespace AgentWars.Core.Operations;

/// <summary>What the engine does with an operation offer this turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationOfferDecision</c>: whether to launch the offered operation, whether to consult the commander about it, and the offer to store.</para>
/// <para>When to use: Made by <see cref="OperationOffers.Decide"/> after each turn.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Launch">Whether the engine launches the operation now.</param>
/// <param name="Consult">Whether the commander is asked about it.</param>
/// <param name="Offer">The offer to store.</param>
public sealed record OperationOfferDecision(bool Launch, bool Consult, OperationOffer Offer);
