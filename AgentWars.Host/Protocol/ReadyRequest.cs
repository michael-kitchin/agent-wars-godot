using System.Collections.Immutable;
using AgentWars.Core.Movement;

namespace AgentWars.Host.Protocol;

/// <summary>Marks the seat Ready and sends its explicit moves in the same message.</summary>
/// <remarks>
/// <para>Purpose: Commits the seat's moves for the turn. Sending it again replaces them. Edits to orders, queues and hires are sent earlier as <see cref="EditRequest"/> messages.</para>
/// <para>When to use: When the player is done planning the named turn.</para>
/// <para>Expected outcome: A new view showing the seat as Ready, or a rejection that names the first bad move and leaves everything as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the moves are for.</param>
/// <param name="Moves">The explicit moves, at most one for each unit, possibly none.</param>
public sealed record ReadyRequest(int TurnNumber, ImmutableArray<UnitMove> Moves) : ClientMessage;
