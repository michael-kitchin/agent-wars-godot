using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Recordings;

/// <summary>One sight line of a recorded turn.</summary>
/// <remarks>
/// <para>Purpose: The Electron game draws a line from the hex where a side stands to a hex that it sees, at the start of the animation. Matches played in the port have none, and the host's playback type has no place for them, so they travel beside it.</para>
/// <para>When to use: In <see cref="RecordingTurn.Sights"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that sees, which gives the line its color.</param>
/// <param name="From">The hex where the seat stands.</param>
/// <param name="To">The hex that it sees.</param>
/// <param name="IsNewContact">Whether the contact is new this turn. A new contact gets a ring and a stronger line.</param>
public sealed record SightBeam(SeatId Seat, HexCell From, HexCell To, bool IsNewContact);
