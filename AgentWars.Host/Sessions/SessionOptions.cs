using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;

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
internal sealed record SessionOptions(int TurnLimit, IReadOnlyDictionary<SeatId, ModelSeat>? ModelSeats = null, bool WaitsForObserver = false)
{
    /// <summary>The clock of the round of talks, of the orders deadline that follows it, and of the waits for the clients at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test reach the time limits by moving a clock instead of waiting.</para>
    /// <para>When to use: Leave it out, except in a test.</para>
    /// <para>Expected outcome: The system clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeProvider Time { get; init; } = TimeProvider.System;

    /// <summary>The seat whose holder may change the options during the match.</summary>
    /// <remarks>
    /// <para>Purpose: A dedicated host names its first human seat, as the multiplayer document says, and a match with no human has none.</para>
    /// <para>When to use: Set when the session is made.</para>
    /// <para>Expected outcome: Null when nobody may change the options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? HostSeat { get; init; }

    /// <summary>Whether the host plays no seat itself.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host nobody holds the host seat, so the connected player with a human seat who signed in first has the control of the host.</para>
    /// <para>When to use: Set by a host that runs with no player of its own.</para>
    /// <para>Expected outcome: False for a solo match, the console and a player who hosts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Dedicated { get; init; }

    /// <summary>The register of the players who signed in, or null for a session that makes its own.</summary>
    /// <remarks>
    /// <para>Purpose: The gate that signs players in and the session that seats them must share one register.</para>
    /// <para>When to use: Set by a host that shares the register between sessions. Read the session's own with <see cref="HostSession.Players"/>.</para>
    /// <para>Expected outcome: Null when nobody signs in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Host.Connections.PlayerRegister? Players { get; init; }

    /// <summary>What the session needs to change its commanders during the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client give a seat its first model and say whether the models plan at the start.</para>
    /// <para>When to use: Set by the local match and by tests.</para>
    /// <para>Expected outcome: The defaults let the models plan and give no seat a model later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderOptions Commanders { get; init; } = new();

    /// <summary>Whether the match was read from a match file.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match that was already over is not played again: the session only shows its result.</para>
    /// <para>When to use: Set by the load.</para>
    /// <para>Expected outcome: False for a new match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoaded { get; init; }

    /// <summary>The choice to keep every prompt, reply and random draw, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the session that its match file holds full detail.</para>
    /// <para>When to use: Set by the entry points when full detail was asked for.</para>
    /// <para>Expected outcome: Null by default, and then nothing is wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal AgentWars.Host.Recording.FullDetail? Detail { get; init; }

    /// <summary>The seats that the load itself handed over.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the recorder say in <c>match_loaded</c> which seats changed hands, and write a frame when any did.</para>
    /// <para>When to use: Set only for a loaded match.</para>
    /// <para>Expected outcome: Empty for a new match and for a load that changed no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public System.Collections.Immutable.ImmutableArray<AgentWars.Core.Seats.SeatId> HandedSeats { get; init; } = [];

    /// <summary>How the stand-in commander is set up, or null when none is.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host answer "stand-in" for a player who dropped. Without it the answer is refused and nothing else's key stands in.</para>
    /// <para>When to use: Set by the host program when it is given the stand-in options.</para>
    /// <para>Expected outcome: Null by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Host.Sessions.StandIns.StandInSetup? StandIn { get; init; }
}
