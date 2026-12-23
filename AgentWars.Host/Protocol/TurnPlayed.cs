using AgentWars.Core.Turns;

namespace AgentWars.Host.Protocol;

/// <summary>What one seat may watch of the turn that has just resolved.</summary>
/// <remarks>
/// <para>Purpose: Lets a client replay the flights, shots, moves and losses of a turn. It is its own message, and not part of <see cref="SeatViewUpdate"/>, because the view says where things stand and this says how they got there. It is not saved with the match.</para>
/// <para>When to use: The host sends it to each seated client once for each resolved turn, and queues it before the new view or the end of the match. The new view can still arrive first, when it takes the place of an older view that was not sent yet, so a client pairs the two by turn number. The playback holds only what that seat may know.</para>
/// <para>Expected outcome: A client that ignores it still plays correctly, and a client that shows it can skip it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playback">The playback of the turn that resolved, for this seat.</param>
public sealed record TurnPlayed(TurnPlayback Playback) : HostMessage
{
    /// <summary>The sight lines of the turn that this client may see.</summary>
    /// <remarks>
    /// <para>Purpose: Lets an observer see what the AI commanders could see at planning time.</para>
    /// <para>When to use: Read by the client with the playback.</para>
    /// <para>Expected outcome: Empty by default. Only an observer gets lines, and only while no active seat is human. One who views as a seat gets that seat's lines only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableArray<AgentWars.Core.Recordings.SightBeam> Sights { get; init; } = [];

    /// <summary>The hexes that the seat lost to another controller without a unit left on them.</summary>
    /// <remarks>
    /// <para>Purpose: The melee combat stage of the playback marks them with the control loss lightning, as the reference does for its one human.</para>
    /// <para>When to use: Read by the client with the playback.</para>
    /// <para>Expected outcome: Empty by default. A seat gets its own, and an observer of every side gets the union over sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableArray<AgentWars.Core.Geometry.HexCell> LostHexes { get; init; } = [];
}
