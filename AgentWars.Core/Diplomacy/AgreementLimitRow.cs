using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>What one kind allows a commander, and what it holds.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementLimitRow</c>: a line of the limits that the prompt lists.</para>
/// <para>When to use: From <see cref="AgreementLimitRows.Read"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind.</param>
/// <param name="Cap">The most partners.</param>
/// <param name="Partners">The partners it is open with now, in seat order.</param>
/// <param name="FreeCount">How many partners may still be added.</param>
/// <param name="OnePerSide">Whether a newer agreement with a side replaces the older one.</param>
public sealed record AgreementLimitRow(AgreementKind Kind, int Cap, ImmutableArray<SeatId> Partners, int FreeCount, bool OnePerSide);
