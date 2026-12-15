using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>The view that an observer gets.</summary>
/// <remarks>
/// <para>Purpose: Carries the match as the observer asked to see it: every side, or one seat's own view. A null <see cref="ViewAs"/> means every side, and then nothing may read <see cref="MatchView.Seat"/> of the view, which holds only the first seat's ID because the record needs one.</para>
/// <para>When to use: The host sends it to an observing client in place of a seat view, after each change that the observer can see.</para>
/// <para>Expected outcome: The client draws it with the code that draws a seat's view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The view.</param>
/// <param name="ViewAs">The seat that the view belongs to, or null for every side.</param>
/// <param name="Seats">The public status of every seat.</param>
public sealed record ObserverViewUpdate(MatchView View, SeatId? ViewAs, ImmutableArray<SeatStatus> Seats) : HostMessage
{
    /// <summary>Whether this client may change the options for messages and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out host seat that observes keeps the controls, so its client must know.</para>
    /// <para>When to use: Read it with each view.</para>
    /// <para>Expected outcome: True only for the client that holds the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChangeOptions { get; init; }

    /// <summary>Every seat's last report.</summary>
    /// <remarks>
    /// <para>Purpose: A client that watches every side has no seat of its own, so no last report. The host sends each seat's last report instead, so the turn summary can name what every side did.</para>
    /// <para>When to use: Read it when the view is of every side.</para>
    /// <para>Expected outcome: One report for each seat that has one, in seat order, only when the observer sees every side. Empty for a player and for an observer who views as one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];
}
