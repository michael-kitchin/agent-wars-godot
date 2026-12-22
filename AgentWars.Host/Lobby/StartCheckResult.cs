using System.Collections.Immutable;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>What the check of a start found.</summary>
/// <remarks>
/// <para>Purpose: Says whether the match could start, what holds it back and whether the start needs a confirmation.</para>
/// <para>When to use: By the lobby, for the state it sends and for the start request.</para>
/// <para>Expected outcome: Read only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reasons">The facts that hold the start back, or that the confirmation is about.</param>
/// <param name="CanStart">Whether nothing blocks the start.</param>
/// <param name="NeedsConfirmation">Whether the start would leave out empty human seats and so needs the confirmed flag.</param>
/// <param name="EmptySeats">The numbers of the human seats with nobody.</param>
internal sealed record StartCheckResult(ImmutableArray<StartReason> Reasons, bool CanStart, bool NeedsConfirmation, ImmutableArray<int> EmptySeats);
