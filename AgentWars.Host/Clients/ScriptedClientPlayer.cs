using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>A scripted player that plays through a <see cref="RemoteConnection"/>.</summary>
/// <remarks>
/// <para>Purpose: The console's join mode and the tests of games with players on other computers need a player that takes a lobby seat, plays a match with the same moves as <see cref="ScriptedPlayer"/> and rides out a lost connection, which a player that holds a raw transport cannot.</para>
/// <para>When to use: After <see cref="RemoteConnection.ConnectAsync"/> signed in.</para>
/// <para>Expected outcome: In a lobby it takes the seat, picks a home, and starts the match when it is in control and every seat is filled. In a match it claims the seat, plans each turn, declines offered battles and leaves a battle it was drawn into after three beats. It ends with the final view when the match ends.</para>
/// <para>Exceptions: <see cref="IOException"/> with the connection's sentence when the connection ended before the match did. <see cref="InvalidOperationException"/> for a rejection that a scripted player cannot answer.</para>
/// </remarks>
public static class ScriptedClientPlayer
{
    /// <summary>How long the loop sleeps when there is nothing to read.</summary>
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(10);

    /// <summary>Plays until the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the whole game of one scripted seat.</para>
    /// <para>When to use: Once for each joined player.</para>
    /// <para>Expected outcome: The final view.</para>
    /// <para>Exceptions: See the type.</para>
    /// </remarks>
    /// <param name="connection">The signed-in connection.</param>
    /// <param name="seat">The seat to take or to claim.</param>
    /// <param name="loadMap">Loads a map by its ID.</param>
    /// <param name="homeFor">Gives the ID of the home that the seat asks for on a map, or null to leave it to the host.</param>
    /// <param name="cancellationToken">Ends the play.</param>
    public static async Task<MatchView> PlayAsync(RemoteConnection connection, SeatId seat, Func<string, GameMap> loadMap, Func<string, SeatId, string?> homeFor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(loadMap);
        ArgumentNullException.ThrowIfNull(homeFor);
        GameLog.Debug("Scripted client player starting for {0}", seat);
        var state = new PlayState(seat, loadMap, homeFor);
        if (connection.State.HostStage == SignInStage.Match)
        {
            await connection.Client!.ClaimAsync(seat).ConfigureAwait(false);
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (connection.TryRead(out ClientUpdate? update))
            {
                if (await ReactAsync(connection.Client!, state, update!).ConfigureAwait(false) is { } final)
                {
                    return final;
                }

                continue;
            }

            if (connection.State.Stage == RemoteStage.Ended)
            {
                throw new IOException(connection.State.Message.Length > 0 ? connection.State.Message : "The connection to the host ended before the match did.");
            }

            await Task.Delay(Poll, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Answers one update.</summary>
    /// <remarks>
    /// <para>Purpose: The same moves as the scripted player of a raw transport, for the updates of a client.</para>
    /// <para>When to use: By <see cref="PlayAsync"/> for each update.</para>
    /// <para>Expected outcome: The final view when the update ended the match, otherwise null.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for a rejection that cannot be answered.</para>
    /// </remarks>
    /// <param name="client">The client of the connection that is up.</param>
    /// <param name="state">What the player remembers.</param>
    /// <param name="update">The update.</param>
    private static async Task<MatchView?> ReactAsync(SeatClient client, PlayState state, ClientUpdate update)
    {
        switch (update)
        {
            case MatchFinished finished:
                GameLog.Info("{0} received {1} lines from other sides", state.Seat, state.Received);
                return finished.View;
            case MessagesArrived lines:
                state.Received = (lines.IsRestart ? 0 : state.Received) + lines.Messages.Count(line => line.From != state.Seat);
                break;
            case LobbyChanged lobby:
                await ReactToLobbyAsync(client, state, lobby.State).ConfigureAwait(false);
                break;
            case MatchStarted started:
                state.MapId = started.MapId;
                break;
            case BattleOffered offer:
                await client.ChooseBattleAsync(offer.TurnNumber, null).ConfigureAwait(false);
                break;
            case BattleArrived { View: { } fight } when fight.Lead.Seat == state.Seat || fight.Opposing.Seat == state.Seat:
                // A scripted party commits an empty beat, and leaves after its third so that a battle always ends.
                await (fight.Beat > 3 ? client.ExitBattleAsync() : client.ReadyBeatAsync(fight.Beat)).ConfigureAwait(false);
                break;
            case BattleArrived { Notice.Ended: true } when state.RefusedOrders is { } orders:
                // A match loaded in an open battle refused the first Ready, and no newer view comes to plan again.
                state.RefusedOrders = null;
                await client.ReadyAsync(state.LastPlannedTurn, orders).ConfigureAwait(false);
                break;
            case RequestRefused { Reason: RejectionReason.BattleInProgress }:
                state.RefusedOrders = state.LastOrders;
                break;
            case RequestRefused { Reason: RejectionReason.InvalidOrders } when state.LastPlannedTurn > 0:
                await client.ReadyAsync(state.LastPlannedTurn, OrderSet.Empty).ConfigureAwait(false);
                break;
            case RequestRefused { Reason: RejectionReason.MessageRefused or RejectionReason.NoBattleOffer or RejectionReason.NotInBattle or RejectionReason.StaleTurn or RejectionReason.InvalidEdit }:
                // A line, an offer or a turn that had passed, or an edit that did not fit: not worth stopping for.
                break;
            case RequestRefused refused:
                throw new Runner.JoinRefusedException(string.IsNullOrWhiteSpace(refused.Detail) ? $"The host rejected a request: {refused.Reason}." : $"The host rejected a request: {SideMessageText.Clean(refused.Detail, 300)}");
            case ViewArrived { IsObserving: false } view when view.View.TurnNumber > state.LastPlannedTurn:
                await PlanAsync(client, state, view.View).ConfigureAwait(false);
                break;
        }

        return null;
    }

    /// <summary>Answers the lobby's state.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the seat, picks the home, and starts the match when this player controls the lobby and nothing is missing.</para>
    /// <para>When to use: By <see cref="ReactAsync"/> for each lobby state.</para>
    /// <para>Expected outcome: At most one request for each step, each sent once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="state">What the player remembers.</param>
    /// <param name="lobby">The lobby's state.</param>
    private static async Task ReactToLobbyAsync(SeatClient client, PlayState state, LobbyStateUpdate lobby)
    {
        if (lobby.YourSeat != state.Seat.Number)
        {
            if (!state.Sat)
            {
                state.Sat = true;
                await client.Lobby.TakeSeatAsync(state.Seat.Number).ConfigureAwait(false);
            }

            return;
        }

        LobbySeat row = lobby.Seats.First(candidate => candidate.Number == state.Seat.Number);
        if (row.HomeId is null && !state.PickedHome && !row.HomeFixed && state.HomeFor(lobby.MapId, state.Seat) is { } home)
        {
            state.PickedHome = true;
            await client.Lobby.PickHomeAsync(state.Seat.Number, home).ConfigureAwait(false);
        }

        if (lobby.YouControl && lobby.CanStart && !state.Started)
        {
            state.Started = true;
            await client.Lobby.StartAsync(false).ConfigureAwait(false);
        }
    }

    /// <summary>Plans one turn and says it is ready.</summary>
    /// <remarks>
    /// <para>Purpose: The scripted moves of a turn.</para>
    /// <para>When to use: For each new view of the seat.</para>
    /// <para>Expected outcome: Edits, lines and the orders were sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="state">What the player remembers.</param>
    /// <param name="view">The seat's view.</param>
    private static async Task PlanAsync(SeatClient client, PlayState state, MatchView view)
    {
        state.LastPlannedTurn = view.TurnNumber;
        GameMap map = state.Map ??= state.LoadMap(view.MapId);
        // The turn clock of a host that has one starts when this is heard, and a host without one ignores it.
        await client.PlaybackFinishedAsync(view.TurnNumber).ConfigureAwait(false);
        CommanderPlan plan = ScriptedPlay.Plan(view, map);
        foreach (var edit in plan.Edits)
        {
            await client.EditAsync(view.TurnNumber, edit).ConfigureAwait(false);
        }

        foreach (StageMessageRequest line in ScriptedTalk.Requests(view))
        {
            await client.StageMessageAsync(line.TurnNumber, line.To, line.Text).ConfigureAwait(false);
        }

        state.LastOrders = plan.Orders;
        state.RefusedOrders = null;
        await client.ReadyAsync(view.TurnNumber, plan.Orders).ConfigureAwait(false);
    }

    /// <summary>What a scripted client player remembers between updates.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the last turn, the last orders and which lobby steps were taken, so that each request is sent once.</para>
    /// <para>When to use: One for each play, by <see cref="PlayAsync"/>.</para>
    /// <para>Expected outcome: Plain fields, used by one task.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that this player plays.</param>
    /// <param name="loadMap">Loads a map.</param>
    /// <param name="homeFor">Gives the home to ask for.</param>
    private sealed class PlayState(SeatId seat, Func<string, GameMap> loadMap, Func<string, SeatId, string?> homeFor)
    {
        /// <summary>The seat that this player plays.</summary>
        public SeatId Seat { get; } = seat;

        /// <summary>Loads a map by its ID.</summary>
        public Func<string, GameMap> LoadMap { get; } = loadMap;

        /// <summary>Gives the home to ask for.</summary>
        public Func<string, SeatId, string?> HomeFor { get; } = homeFor;

        /// <summary>The map of the match once it is known.</summary>
        public GameMap? Map { get; set; }

        /// <summary>The map's ID from the match's start.</summary>
        public string? MapId { get; set; }

        /// <summary>The last turn that was planned.</summary>
        public int LastPlannedTurn { get; set; }

        /// <summary>The orders of the last turn.</summary>
        public OrderSet LastOrders { get; set; } = OrderSet.Empty;

        /// <summary>The orders that a battle made the host refuse, to be sent again when it ends.</summary>
        public OrderSet? RefusedOrders { get; set; }

        /// <summary>How many lines other sides have written.</summary>
        public int Received { get; set; }

        /// <summary>Whether the seat was asked for.</summary>
        public bool Sat { get; set; }

        /// <summary>Whether a home was asked for.</summary>
        public bool PickedHome { get; set; }

        /// <summary>Whether the start was asked for.</summary>
        public bool Started { get; set; }
    }
}
