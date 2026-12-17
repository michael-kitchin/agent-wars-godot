namespace AgentWars.Host.Protocol;

/// <summary>Sets whether a seat is offered tactical battles.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's "Offer tactical battles" preference: a seat that does not offer is not asked, and its contested hexes are left to the strategic dice.</para>
/// <para>When to use: At any time, by a seated human.</para>
/// <para>Expected outcome: The seat's setting changes. It is on by default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Offer">Whether the seat is offered battles.</param>
public sealed record OfferBattlesRequest(bool Offer) : ClientMessage;
