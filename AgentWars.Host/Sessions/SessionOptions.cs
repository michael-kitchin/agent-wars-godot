using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>How a session plays its match.</summary>
/// <remarks>
/// <para>Purpose: Groups the choices that differ between the console, the client and the tests, so the session's constructor stays short.</para>
/// <para>When to use: Given to <see cref="HostSession"/> when it is made.</para>
/// <para>Expected outcome: An immutable value. The session checks the turn limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnLimit">The number of turns to play, at least 1.</param>
/// <param name="ModelSeats">The AI seats that a model leads. Null means that the pool's commander leads them all.</param>
/// <param name="WaitsForObserver">True for a match that, while no human plays, resolves no turn until an observer is there and asks.</param>
internal sealed record SessionOptions(int TurnLimit, IReadOnlyDictionary<SeatId, ModelSeat>? ModelSeats = null, bool WaitsForObserver = false);
