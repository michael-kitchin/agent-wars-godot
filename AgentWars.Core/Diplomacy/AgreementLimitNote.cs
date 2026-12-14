using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>What a commander was told about the entries that it could not record.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementLimitNote</c>: the entries of the commander's last talk that the limits left out. The next prompt shows it once.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.LimitNotes"/>.</para>
/// <para>Expected outcome: An immutable value. A note has at least one entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The commander.</param>
/// <param name="TurnNumber">The turn of the talk.</param>
/// <param name="Entries">The entries that were not recorded.</param>
public sealed record AgreementLimitNote(SeatId Seat, int TurnNumber, ImmutableArray<NotRecordedAgreement> Entries);
