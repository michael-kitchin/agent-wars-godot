using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>The requests of a seat's player, which every kind of match session sends the same way.</summary>
/// <remarks>
/// <para>Purpose: A match in this process, a joined match and a match that this player hosts all send the same requests through a <see cref="SeatClient"/>. This class holds how they are sent, so that the three sessions differ only in where the client comes from and in what closing means.</para>
/// <para>When to use: Derive from it. A session gives the client through <see cref="Client"/>, and a client that is null (a connection that is being mended) drops the request, which is never sent again.</para>
/// <para>Expected outcome: The player's own requests and the battle's keep their order. A failed send is logged once.</para>
/// <para>Exceptions: None from the members.</para>
/// </remarks>
internal abstract class SeatRequestSession : IMatchSession
{
    /// <summary>Whether <see cref="Close"/> was called.</summary>
    private int _closed;

    /// <summary>The updates that were handed back to be read again.</summary>
    private readonly Queue<ClientUpdate> _held = new();

    /// <summary>The requests of the player's own and of a battle, which keep their order.</summary>
    private readonly RequestLine _line = new(exception => GameLog.Error(exception, "A request to the match failed"));

    /// <inheritdoc />
    public event Action? Acted;

    /// <inheritdoc />
    public abstract ICommanderControls? Commanders { get; }

    /// <inheritdoc />
    public virtual RemoteState? Link => null;

    /// <inheritdoc />
    public virtual AgentWars.Host.Replay.MatchFileAccess? Files => null;

    /// <inheritdoc />
    public bool CommandersWait => Commanders is { PlanningOn: false, AnySideHasModel: true };

    /// <summary>The client that requests go through now, or null while there is none.</summary>
    /// <remarks>
    /// <para>Purpose: A joined session gets a new client after every reconnection, so it is read for each request.</para>
    /// <para>When to use: By the request methods.</para>
    /// <para>Expected outcome: The client of the connection that is up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected abstract SeatClient? Client { get; }

    /// <summary>The client that lobby requests go through now, or null while there is none.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby screens send their requests from the thread pool through whichever client the session has.</para>
    /// <para>When to use: By <see cref="JoinedLobby.Send"/>.</para>
    /// <para>Expected outcome: The same client as the session's own requests use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatClient? ActiveClient => Client;

    /// <summary>Whether <see cref="Close"/> has been called.</summary>
    /// <remarks>
    /// <para>Purpose: A request after the close is dropped.</para>
    /// <para>When to use: By a derived session that must check.</para>
    /// <para>Expected outcome: True after the first call of <see cref="Close"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected bool IsClosed => Volatile.Read(ref _closed) != 0;

    /// <inheritdoc />
    public abstract bool TryRead(out ClientUpdate? update);

    /// <summary>Gives updates back to be read again, before anything newer.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby reads updates that only the match screen uses, and hands them back when the match starts.</para>
    /// <para>When to use: When the map of a starting match begins to load.</para>
    /// <para>Expected outcome: A derived session's <see cref="TryRead"/> gives these first, through <see cref="TryReadHeld"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="updates">The updates, in the order they came.</param>
    public void PushBack(IEnumerable<ClientUpdate> updates)
    {
        foreach (ClientUpdate update in updates)
        {
            _held.Enqueue(update);
        }
    }

    /// <summary>Takes the next update that was handed back.</summary>
    /// <remarks>
    /// <para>Purpose: One queue for every session.</para>
    /// <para>When to use: First in a derived <see cref="TryRead"/>.</para>
    /// <para>Expected outcome: True with the oldest handed-back update, false when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    protected bool TryReadHeld(out ClientUpdate? update) => _held.TryDequeue(out update);

    /// <inheritdoc />
    public void ChangeOptions(MatchOptionsDraft draft, bool rules, bool talk) => Send(async client =>
    {
        if (rules)
        {
            await client.ChangeRulesAsync(draft.Rule, draft.Rule == VictoryRule.MostCityHexesAtTurnLimit ? draft.TurnLimit : null, new MatchBonusLevels(draft.Origin, draft.Terrain, draft.Weather, draft.Tech)).ConfigureAwait(false);
        }

        if (talk)
        {
            string timer = draft.TurnTimerMinutes == 0 ? "off" : draft.TurnTimerMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var battles = new BattleOptionValues(draft.AiOnlyBattles, AiOnlyBeatLimit.ToStored(draft.BeatLimit), draft.HumanBattles, HumanBeatLimits.ToStored(draft.HumanBeatLimit));
            await client.ChangeOptionsAsync(draft.AiMessages, draft.Agreements, draft.SightCues, new HumanOptionValues(timer, draft.PlayerDrops, draft.PauseOnDisconnect), battles).ConfigureAwait(false);
        }
    });

    /// <inheritdoc />
    public void Ready(int turnNumber, OrderSet orders) => Act(client => client.ReadyAsync(turnNumber, orders));

    /// <summary>Sends the drafts because the host asked for them when the turn clock ran out.</summary>
    /// <remarks>
    /// <para>Purpose: The answer to a send-now message, which takes the same orders as Ready and is not the player's own press.</para>
    /// <para>When to use: Only after <see cref="SendNowArrived"/> for a turn.</para>
    /// <para>Expected outcome: The request goes out in line with the player's earlier edits. The host keeps the legal orders and says what it dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that was asked for.</param>
    /// <param name="orders">The draft orders.</param>
    public void TimedReady(int turnNumber, OrderSet orders) => Line(client => client.TimedReadyAsync(turnNumber, orders));

    /// <summary>Answers the host's request for the orders of a beat whose clock ran out.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the drafts of the beat as Ready would, so the host marks this party ready.</para>
    /// <para>When to use: When the beat clock's send-now message arrives and this client has a beat of that number open.</para>
    /// <para>Expected outcome: One request is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that was asked for.</param>
    /// <param name="orders">The drafted orders.</param>
    public void TimedBeatReady(int beat, BeatOrders orders) => Line(client => client.TimedBeatReadyAsync(beat, orders));

    /// <inheritdoc />
    public void Unready(int turnNumber) => Act(client => client.UnreadyAsync(turnNumber));

    /// <inheritdoc />
    public void Edit(int turnNumber, SeatEdit edit) => Act(client => client.EditAsync(turnNumber, edit));

    /// <inheritdoc />
    public void Edits(int turnNumber, ImmutableArray<SeatEdit> edits) => Act(client => client.EditsAsync(turnNumber, edits));

    /// <inheritdoc />
    public void StageMessage(int turnNumber, SeatId? to, string text) => Act(client => client.StageMessageAsync(turnNumber, to, text));

    /// <inheritdoc />
    public void CancelMessage(int turnNumber, SeatId? to) => Act(client => client.CancelMessageAsync(turnNumber, to));

    /// <inheritdoc />
    public void Observe(SeatId? viewAs) => Send(client => client.ObserveAsync(viewAs));

    /// <inheritdoc />
    public void PlaybackFinished(int turnNumber) => Send(client => client.PlaybackFinishedAsync(turnNumber));

    /// <inheritdoc />
    public void ChooseBattle(int turnNumber, HexCell? fight) => Send(client => client.ChooseBattleAsync(turnNumber, fight));

    /// <inheritdoc />
    public void ReadyBeat(int beat, BeatOrders? orders = null) => Line(client => client.ReadyBeatAsync(beat, orders));

    /// <inheritdoc />
    public void StartBattle(HexCell cell) => Line(client => client.StartBattleAsync(cell));

    /// <inheritdoc />
    public void OfferBattles(bool offer) => Line(client => client.OfferBattlesAsync(offer));

    /// <inheritdoc />
    public void EditBattleCargo(HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit) => Line(client => client.EditBattleCargoAsync(cell, carrier, slot, unit));

    /// <inheritdoc />
    public void ExitBattle() => Line(client => client.ExitBattleAsync());

    /// <inheritdoc />
    public void ReplayTurns(int request) => Send(client => client.Replay.TurnsAsync(request));

    /// <inheritdoc />
    public void ReplayStep(int request, int turn) => Send(client => client.Replay.StepAsync(request, new AgentWars.Core.Timelines.TimelineStep(turn, null, 0)));

    /// <inheritdoc />
    public void ReplayBeats(int request, string battle) => Send(client => client.Replay.BeatsAsync(request, battle));

    /// <inheritdoc />
    public void ReplayBeat(int request, string battle, int beat) => Send(client => client.Replay.BeatAsync(request, battle, beat));

    /// <summary>Stops the session and frees what it holds, without blocking the caller.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match or closing the window must not freeze the window.</para>
    /// <para>When to use: On every way back to the new-game screen and on exit.</para>
    /// <para>Expected outcome: <see cref="CloseAsync"/> runs once, through <see cref="MatchSession.Closings"/>, so that a quit waits for it. A second call does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        MatchSession.Closings.Run(CloseAsync);
    }

    /// <summary>Frees what the session holds, in the order that keeps the match file whole.</summary>
    /// <remarks>
    /// <para>Purpose: What closing means for this kind of session: the local match closes its file, a guest says that it leaves, and a host says goodbye to everyone.</para>
    /// <para>When to use: By <see cref="Close"/> only.</para>
    /// <para>Expected outcome: Everything the session holds is disposed.</para>
    /// <para>Exceptions: None expected. A failure is logged by <see cref="PendingClosings"/>.</para>
    /// </remarks>
    protected abstract Task CloseAsync();

    /// <summary>Puts a send at the end of the line of requests that keep their order.</summary>
    /// <remarks>
    /// <para>Purpose: A cargo edit must reach the host before the Ready that follows it, and an order before a marker's click, so these requests and the player's own edits, messages and Ready keep their order.</para>
    /// <para>When to use: By the battle request methods and by <see cref="Act"/>.</para>
    /// <para>Expected outcome: The send starts when the earlier ones have finished. A failure is logged and does not block the next. With no client the request is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">The send, given the client that is up when it starts.</param>
    private void Line(Func<SeatClient, Task> send)
    {
        if (IsClosed)
        {
            return;
        }

        _ = _line.EnqueueAsync(() => Client is { } client ? send(client) : Task.CompletedTask);
    }

    /// <summary>Sends one of the player's own requests and says so.</summary>
    /// <remarks>
    /// <para>Purpose: Raises <see cref="Acted"/> and then sends the request in the order of <see cref="Line"/>.</para>
    /// <para>When to use: For a request that the player made on purpose.</para>
    /// <para>Expected outcome: The request is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">Sends the request.</param>
    private void Act(Func<SeatClient, Task> send)
    {
        Acted?.Invoke();
        Line(send);
    }

    /// <summary>Starts a request that needs no order.</summary>
    /// <remarks>
    /// <para>Purpose: The requests whose order does not matter go out at once on the thread pool.</para>
    /// <para>When to use: By the request methods that need no order.</para>
    /// <para>Expected outcome: The request is on its way. A failure is logged. With no client the request is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">The send, given the client that is up when it starts.</param>
    private void Send(Func<SeatClient, Task> send)
    {
        if (IsClosed)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                if (Client is { } client)
                {
                    await send(client).ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Error(exception, "A request to the match failed");
            }
        });
    }
}
