using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>The facts that decide what the Ready button shows.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="ReadyState.Of"/>.</para>
/// <para>When to use: Built by the console each time a view, a status or the second changes.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReadyInput
{
    /// <summary>Every seat of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The counts of ready and waiting seats.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: One entry per seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SeatReadiness> Seats { get; init; }

    /// <summary>The seat that this client plays, or null while observing.</summary>
    /// <remarks>
    /// <para>Purpose: An observer has no Ready.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The seat, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Viewer { get; init; }

    /// <summary>Whether the host is resolving the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Selects the Resolving state.</para>
    /// <para>When to use: From the moment the last Ready is sent until the playback or view arrives.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsResolving { get; init; }

    /// <summary>Whether a playback is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Selects the Playback state.</para>
    /// <para>When to use: While the playback runs.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaybackRunning { get; init; }

    /// <summary>The turn that is playing back or that was just resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The Playback state names it.</para>
    /// <para>When to use: While the playback runs.</para>
    /// <para>Expected outcome: The turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int PlaybackTurn { get; init; }

    /// <summary>The commanders that are planning now.</summary>
    /// <remarks>
    /// <para>Purpose: Shows "AI: mm:ss (xn)" while a commander plans, and only then.</para>
    /// <para>When to use: Built again at least once a second while a commander plans.</para>
    /// <para>Expected outcome: <see cref="PlanningClock.None"/> by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlanningClock Planning { get; init; }
}
