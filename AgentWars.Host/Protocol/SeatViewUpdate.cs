using System.Collections.Immutable;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>The current view for one seat, with every seat's public status.</summary>
/// <remarks>
/// <para>Purpose: The only game data a client receives while the match runs.</para>
/// <para>When to use: Sent to a seat whenever its view or any seat's status changes.</para>
/// <para>Expected outcome: Holds only what the seat may see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The seat's own view.</param>
/// <param name="Seats">The public status of each seat.</param>
public sealed record SeatViewUpdate(MatchView View, ImmutableArray<SeatStatus> Seats) : HostMessage
{
    /// <summary>Whether this client may change the options for messages and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client whether to offer the controls.</para>
    /// <para>When to use: Read it with each view.</para>
    /// <para>Expected outcome: True only for the client that holds the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChangeOptions { get; init; }

    /// <summary>Whether the battle in progress waits for a human party to come back.</summary>
    /// <remarks>
    /// <para>Purpose: A battle whose human parties have all dropped plays no beat until one of them reclaims its seat, and every client shows it as waiting.</para>
    /// <para>When to use: Read it with each view.</para>
    /// <para>Expected outcome: True only while a battle is in progress and every human party's seat is vacant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BattlePaused { get; init; }

    /// <summary>The birth records of the units and casualties that the view names.</summary>
    /// <remarks>
    /// <para>Purpose: A human player reads the Bonuses tooltip of every unit it sees, and of a casualty in the turn summary.</para>
    /// <para>When to use: Read it with the view. It is never part of <see cref="MatchView"/>, so no AI side gets it.</para>
    /// <para>Expected outcome: One record for each unit in the view and each casualty of the last turn that the seat's report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];
}
