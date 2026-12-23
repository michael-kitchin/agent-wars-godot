using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.State;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Orders;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Turns;
using AgentWars.Host.Commanders;
using AgentWars.Host.Recording;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions;

/// <summary>What <see cref="TurnCycle"/> works with.</summary>
/// <remarks>
/// <para>Purpose: Groups the parts of a session that the turn cycle reads, so that its constructor takes one argument.</para>
/// <para>When to use: By <see cref="HostSession"/> when it makes its turn cycle.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnCycleParts
{
    /// <summary>The seats of the match.</summary>
    public required SessionSeats Seating { get; init; }

    /// <summary>The list of seats as it is now, after any handover.</summary>
    public SeatList Seats => Seating.Current;

    /// <summary>The match.</summary>
    public required HostedMatch Match { get; init; }

    /// <summary>The seat claims.</summary>
    public required SeatClaims Claims { get; init; }

    /// <summary>The observers.</summary>
    public required Observers Observers { get; init; }

    /// <summary>Sends views and playbacks.</summary>
    public required SessionBroadcast Broadcast { get; init; }

    /// <summary>The message feed that is flushed with each view.</summary>
    public required MessageFeed Feed { get; init; }

    /// <summary>The AI consultations.</summary>
    public required AiConsultations Consultations { get; init; }

    /// <summary>Keeps the state after each resolved turn.</summary>
    public required SessionKeeper Keeper { get; init; }

    /// <summary>The last turn of the match.</summary>
    public required int TurnLimit { get; init; }

    /// <summary>Consults the model-led parties of a battle.</summary>
    public required BattleConsultations Battling { get; init; }

    /// <summary>Checks battle requests and sends battle offers.</summary>
    public required BattleRequests Offers { get; init; }

    /// <summary>Whether an all-AI match with no observer waits for one.</summary>
    public required bool WaitsForObserver { get; init; }

    /// <summary>The commanders, whose planning switch a battle started in planning keeps.</summary>
    public required CommanderRoster Roster { get; init; }

    /// <summary>Says whose request for the next turn counts when only watchers are left.</summary>
    public required HostControl Control { get; init; }

    /// <summary>The pause that holds the match while it waits for a dropped player.</summary>
    /// <remarks>
    /// <para>Purpose: The cycle resolves nothing, starts no consultation and no battle while it holds.</para>
    /// <para>When to use: By the cycle's checks.</para>
    /// <para>Expected outcome: The session's pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Pausing.MatchPause Pause { get; init; }

    /// <summary>The seats that the stand-in commander plays.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in takes over just before the consultations of a turn start.</para>
    /// <para>When to use: By the cycle when it starts a turn's consultations.</para>
    /// <para>Expected outcome: The session's stand-in seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StandIns.StandInSeats StandIns { get; init; }

    /// <summary>How the consultations of a turn relate to the battles that open it.</summary>
    /// <remarks>
    /// <para>Purpose: The turn cycle asks it when to begin the consultations, whether a battle waits for a plan, and when planning opens.</para>
    /// <para>When to use: Set when the session is built.</para>
    /// <para>Expected outcome: The session's opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TurnOpening Opening { get; init; }
}
