
namespace AgentWars.Host.Sessions;

/// <summary>What <see cref="SessionRequests"/> works with.</summary>
/// <remarks>
/// <para>Purpose: Groups the parts of a session that the request handler reads, so that its constructor takes one argument.</para>
/// <para>When to use: By <see cref="HostSession"/> when it makes its request handler.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SessionRequestsParts
{
    /// <summary>The match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the match part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostedMatch Match { get; init; }

    /// <summary>The seat claims.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the claims part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatClaims Claims { get; init; }

    /// <summary>The observers.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the observers part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Observers Observers { get; init; }

    /// <summary>Builds the views the answers carry.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the broadcast part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SessionBroadcast Broadcast { get; init; }

    /// <summary>Changes the match's options.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the options part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OptionRequests Options { get; init; }

    /// <summary>Applies the orders of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the seats part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatRequests Seats { get; init; }

    /// <summary>Holds the turn's commitments and sends the views.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="SessionRequests"/> the cycle part of the session.</para>
    /// <para>When to use: Set when <see cref="HostSession"/> builds its request handler.</para>
    /// <para>Expected outcome: The session's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TurnCycle Cycle { get; init; }
}
