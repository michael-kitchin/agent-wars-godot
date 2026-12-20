using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions.StandIns;

/// <summary>What <see cref="StandInSeats"/> reads and changes.</summary>
/// <remarks>
/// <para>Purpose: Keeps the constructor of the stand-in's seats to one argument, and names each part that it needs.</para>
/// <para>When to use: Once, when the session is made.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StandInParts
{
    /// <summary>How the stand-in is set up, or null when none is.</summary>
    /// <remarks>
    /// <para>Purpose: Without it the answer "stand-in" is refused.</para>
    /// <para>When to use: By <see cref="StandInSeats.IsSetUp"/> and each hand-over.</para>
    /// <para>Expected outcome: The session's option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandInSetup? Setup { get; init; }

    /// <summary>The match that changes.</summary>
    public required HostedMatch Match { get; init; }

    /// <summary>The seats of the session.</summary>
    public required SessionSeats Seating { get; init; }

    /// <summary>Which client holds which seat.</summary>
    public required SeatClaims Claims { get; init; }

    /// <summary>The commanders, which get one for the stand-in.</summary>
    public required CommanderRoster Roster { get; init; }

    /// <summary>The keeper that writes the match.</summary>
    public required SessionKeeper Keeper { get; init; }

    /// <summary>The consultations, one of which a return cancels.</summary>
    public required AiConsultations Consultations { get; init; }

    /// <summary>The consultations of a battle's beats, which forget a seat that changes hands.</summary>
    public required Battles.BattleConsultations Battling { get; init; }

    /// <summary>The commitments of the turn as they are now.</summary>
    /// <remarks>
    /// <para>Purpose: The turn cycle replaces its commitments after each turn, so the stand-in asks for them each time.</para>
    /// <para>When to use: When a seat returns.</para>
    /// <para>Expected outcome: The turn cycle's current commitments.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<TurnCommitments> Commitments { get; init; }
}
