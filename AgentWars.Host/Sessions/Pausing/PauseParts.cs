using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions.Pausing;

/// <summary>What <see cref="MatchPause"/> reads and acts on.</summary>
/// <remarks>
/// <para>Purpose: Keeps the pause's constructor to one argument, and names each part that it needs.</para>
/// <para>When to use: Once, when the session is made.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PauseParts
{
    /// <summary>The match whose state the pause reads.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the options, the open battle and which seats are still in.</para>
    /// <para>When to use: By every check of the pause.</para>
    /// <para>Expected outcome: The session's match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostedMatch Match { get; init; }

    /// <summary>The seats that the stand-in commander plays.</summary>
    /// <remarks>
    /// <para>Purpose: The answer "stand-in" is handed to it.</para>
    /// <para>When to use: By the answer of the pause.</para>
    /// <para>Expected outcome: The session's stand-in seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StandIns.StandInSeats StandIns { get; init; }

    /// <summary>The seats of the session as they are now.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the human seats, also after a handover changed one.</para>
    /// <para>When to use: By every check of the pause.</para>
    /// <para>Expected outcome: The session's seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SessionSeats Seating { get; init; }

    /// <summary>Which client holds which seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells who is connected, and who gets the pause message.</para>
    /// <para>When to use: By every check of the pause.</para>
    /// <para>Expected outcome: The session's claims.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatClaims Claims { get; init; }

    /// <summary>Who makes the host's choices.</summary>
    /// <remarks>
    /// <para>Purpose: Says who may answer for a dropped player.</para>
    /// <para>When to use: By the requests of the pause.</para>
    /// <para>Expected outcome: The session's control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostControl Control { get; init; }

    /// <summary>Writes the match file.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the match when a pause begins, so that an operator can stop the program and load it later.</para>
    /// <para>When to use: When a pause begins and when a battle is left.</para>
    /// <para>Expected outcome: The session's keeper.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SessionKeeper Keeper { get; init; }

    /// <summary>The session's time.</summary>
    /// <remarks>
    /// <para>Purpose: Times the question and its two minutes, so that tests move time by hand.</para>
    /// <para>When to use: By the clock of the question.</para>
    /// <para>Expected outcome: The session's time provider.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimeProvider Time { get; init; }

    /// <summary>Posts an event to the session's loop.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the clock of the question wake the loop.</para>
    /// <para>When to use: By the clock of the question.</para>
    /// <para>Expected outcome: The session's queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<SessionEvent, Task> Post { get; init; }
}
