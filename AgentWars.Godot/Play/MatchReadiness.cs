using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>Turns the host's seat statuses into what the Ready button and the bar read.</summary>
/// <remarks>
/// <para>Purpose: The presentation models never see a host type, so the match chrome maps the statuses here. It also keeps the once-a-second tick cheap: only the Ready button's state is rebuilt each second, and the bar and the order rows are left alone.</para>
/// <para>When to use: By <see cref="MatchChrome"/> with each view and each second.</para>
/// <para>Expected outcome: Readiness records, and the Ready button's state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchReadiness
{
    /// <summary>Maps the statuses of the seats to readiness records.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is ready when its phase says so, and knocked out when the view's summary says so.</para>
    /// <para>When to use: With each view.</para>
    /// <para>Expected outcome: One record for each status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The public status of every seat.</param>
    /// <param name="view">The view on screen.</param>
    /// <param name="presence">Whether each seat's person is here, away or never came. Solo play passes nothing, and every seat is here.</param>
    public static ImmutableArray<SeatReadiness> Of(ImmutableArray<SeatStatus> seats, MatchView view, Func<SeatId, SeatPresence>? presence = null) =>
        [.. seats.Select(status => new SeatReadiness(status.Seat, status.Kind, status.Phase == SeatPhase.Ready, view.Seats.Any(summary => summary.Id == status.Seat && summary.Knockout is not null)) { IsStandIn = status.IsStandIn, Presence = presence?.Invoke(status.Seat) ?? SeatPresence.Present })];

    /// <summary>Works out the state of the Ready button.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the readiness, the viewer, the time since the view arrived and the playback.</para>
    /// <para>When to use: With each view and each second.</para>
    /// <para>Expected outcome: The state. A turn that every seat has declared ready reads Resolving, never Un-ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="readiness">The readiness records.</param>
    /// <param name="viewer">The viewer, or null when every side is watched.</param>
    /// <param name="waitSeconds">The whole seconds since the view arrived.</param>
    /// <param name="playing">Whether a playback is running.</param>
    /// <param name="playingTurn">The turn that plays.</param>
    public static ReadyState StateOf(ImmutableArray<SeatReadiness> readiness, SeatId? viewer, int waitSeconds, bool playing, int playingTurn) =>
        ReadyState.Of(new ReadyInput { Seats = readiness, Viewer = viewer, AiWaitSeconds = waitSeconds, PlaybackRunning = playing, PlaybackTurn = playingTurn });
}
