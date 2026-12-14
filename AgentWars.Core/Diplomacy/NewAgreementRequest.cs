using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>One new entry of a reply that the limits may refuse.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementNewRequest</c>.</para>
/// <para>When to use: When the new entries of a reply are chosen.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The position in the reply.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Counterpart">The partner.</param>
/// <param name="Identity">Equal for entries that are copies of each other.</param>
/// <param name="RepeatsOpen">Whether the entry repeats an open agreement.</param>
public sealed record NewAgreementRequest(int Index, AgreementKind Kind, SeatId Counterpart, string Identity, bool RepeatsOpen);
