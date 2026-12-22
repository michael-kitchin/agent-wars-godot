using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Pausing;

/// <summary>What the pause says to every seated client, before a client's own right to answer is added.</summary>
/// <remarks>
/// <para>Purpose: Lets the pause tell whether anything changed since it last spoke.</para>
/// <para>When to use: By <see cref="MatchPause"/>.</para>
/// <para>Expected outcome: Two facts are the same when the match, the cause, the seats, the question and the start are.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Paused">Whether the match plays nothing.</param>
/// <param name="Cause">Why, or whom a battle waits for.</param>
/// <param name="Seats">The seats waited for, in seat order.</param>
/// <param name="QuestionOpen">Whether somebody has yet to answer.</param>
/// <param name="Since">When it began, or null.</param>
internal sealed record PauseFacts(bool Paused, PauseCause Cause, ImmutableArray<SeatId> Seats, bool QuestionOpen, DateTimeOffset? Since)
{
    /// <summary>Nothing waits.</summary>
    /// <remarks>
    /// <para>Purpose: The state of every match that nobody dropped out of.</para>
    /// <para>When to use: As the first value of the pause.</para>
    /// <para>Expected outcome: A fact set that says nothing is paused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PauseFacts Idle { get; } = new(false, PauseCause.None, [], false, null);

    /// <summary>Tells whether anything waits.</summary>
    /// <remarks>
    /// <para>Purpose: A client needs a message while something waits, and one more when it stops.</para>
    /// <para>When to use: By the pause, before it publishes.</para>
    /// <para>Expected outcome: True when the match is paused or a battle waits for named seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Active => Paused || Cause != PauseCause.None;

    /// <summary>Compares two fact sets by value, with the seats in order.</summary>
    /// <remarks>
    /// <para>Purpose: A record of an immutable array compares the array by reference.</para>
    /// <para>When to use: By the pause, to decide whether to speak.</para>
    /// <para>Expected outcome: True when every fact is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other facts, or null.</param>
    public bool Same(PauseFacts? other) =>
        other is not null && Paused == other.Paused && Cause == other.Cause && QuestionOpen == other.QuestionOpen && Since == other.Since && Seats.AsSpan().SequenceEqual(other.Seats.AsSpan());
}
