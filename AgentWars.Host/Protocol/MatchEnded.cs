using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>Ends the match for one client and carries its final view.</summary>
/// <remarks>
/// <para>Purpose: Sent after the last turn instead of another planning view.</para>
/// <para>When to use: Once to each seated client when the match ends.</para>
/// <para>Expected outcome: The client's turn number is one past the last turn played.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FinalView">The seat's own final view.</param>
public sealed record MatchEnded(MatchView FinalView) : HostMessage
{
    /// <summary>Tells whether the final view is an observer's.</summary>
    /// <remarks>
    /// <para>Purpose: A client that holds a seat and also observes gets one message, so the message must say which view it holds.</para>
    /// <para>When to use: Read by clients when they show the end.</para>
    /// <para>Expected outcome: True for an observer's final view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsObserver { get; init; }

    /// <summary>The birth records of the units and casualties that the view names.</summary>
    /// <remarks>
    /// <para>Purpose: A human player reads the Bonuses tooltip of every unit it sees, and of a casualty in the turn summary.</para>
    /// <para>When to use: Read it with the view. It is never part of <see cref="MatchView"/>, so no AI side gets it.</para>
    /// <para>Expected outcome: One record for each unit in the view and each casualty of the last turn that the seat's report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];

    /// <summary>Every seat's last report.</summary>
    /// <remarks>
    /// <para>Purpose: A client that watches every side has no seat of its own, so no last report. The host sends each seat's last report instead, so the turn summary can name what every side did.</para>
    /// <para>When to use: Read it when the view is of every side.</para>
    /// <para>Expected outcome: One report for each seat that has one, in seat order, only when the observer sees every side. Empty for a player and for an observer who views as one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];

    /// <summary>The seat that an observer's final view belongs to, or null for every side.</summary>
    /// <remarks>
    /// <para>Purpose: Says whose view <see cref="FinalView"/> is, when <see cref="IsObserver"/> is true. When it is null, nothing may read the view's seat.</para>
    /// <para>When to use: Read by clients when they show the end.</para>
    /// <para>Expected outcome: Null for a seat's own final view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? ViewAs { get; init; }
}
