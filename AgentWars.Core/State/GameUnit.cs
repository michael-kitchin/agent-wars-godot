using AgentWars.Core.Seats;

namespace AgentWars.Core.State;

/// <summary>One unit on the stub game's line. A stand-in for the real rules' units.</summary>
/// <remarks>
/// <para>Purpose: Gives the host something to move and the views something to hide.</para>
/// <para>When to use: Inside <see cref="GameState"/> and the seat views.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit's name, such as <c>seat2-unit1</c>.</param>
/// <param name="Owner">The seat that owns it.</param>
/// <param name="Cell">The cell it stands on, counted from 0.</param>
public sealed record GameUnit(string Id, SeatId Owner, int Cell);
