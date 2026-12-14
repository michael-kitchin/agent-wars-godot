using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>The facts of one open agreement that the re-check reads.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementCapRow</c>.</para>
/// <para>When to use: When the game closes agreements that the limits no longer allow.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Counterpart">The partner.</param>
/// <param name="StartTurn">The first turn.</param>
public sealed record AgreementCapRow(int Id, AgreementKind Kind, SeatId Counterpart, int StartTurn);
