using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Tells a seated client that the match is paused, or waits for a dropped player in a battle.</summary>
/// <remarks>
/// <para>Purpose: Lets a client show who the match waits for, whether the question is open, and whether this client may answer it.</para>
/// <para>When to use: When the pause begins, ends or changes, and again when the two minutes of a dedicated host have passed. Only to clients that hold a seat. Never in a match that nobody dropped out of.</para>
/// <para>Expected outcome: A client that attaches while a pause holds gets one at once. The message names seats and never a player or an address.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Paused">Whether the match plays no turn, beat or battle now.</param>
/// <param name="Cause">Why, or whom a battle waits for.</param>
/// <param name="Seats">The seats that the pause or the battle waits for. Empty when nobody is connected.</param>
/// <param name="QuestionOpen">Whether somebody has yet to answer for a seat.</param>
/// <param name="Since">When the pause or the question began, or null when nothing waits.</param>
/// <param name="CanAnswer">Whether this client may send <see cref="AnswerDropRequest"/> now.</param>
/// <param name="ResumedAfterEmpty">Whether this is the first client to come back to a match that was paused with nobody in it.</param>
public sealed record PauseUpdate(bool Paused, PauseCause Cause, ImmutableArray<SeatId> Seats, bool QuestionOpen, DateTimeOffset? Since, bool CanAnswer, bool ResumedAfterEmpty) : HostMessage;
