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
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>One match that this client hosts and plays in its own process.</summary>
/// <remarks>
/// <para>Purpose: Owns the <see cref="LocalMatch"/> and the <see cref="SeatClient"/> that talks to it, so no widget touches either. Requests go out from the thread pool and never block a frame. Updates are read from the main thread only.</para>
/// <para>When to use: Started by the game client after the map has loaded, and closed on every way back to the new-game screen or on exit.</para>
/// <para>Expected outcome: The first update is the opening view. A failed send is logged once and shows up as a closed connection.</para>
/// <para>Exceptions: None from the members. <see cref="StartAsync"/> throws what <see cref="LocalMatch.StartAsync"/> throws.</para>
/// </remarks>
internal sealed class MatchSession
{
    /// <summary>The running match.</summary>
    private readonly LocalMatch _match;

    /// <summary>The client that pairs views with playbacks.</summary>
    private readonly SeatClient _client;

    /// <summary>Whether <see cref="Close"/> was called.</summary>
    private int _closed;

    /// <summary>The requests of the player's own and of a battle, which keep their order.</summary>
    private readonly RequestLine _line = new(exception => GameLog.Error(exception, "A request to the match failed"));

    /// <summary>Wraps a started match.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the match and its client.</para>
    /// <para>When to use: By <see cref="StartAsync"/>.</para>
    /// <para>Expected outcome: A session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match.</param>
    /// <param name="client">The client.</param>
    private MatchSession(LocalMatch match, SeatClient client)
    {
        _match = match;
        _client = client;
    }

    /// <summary>Starts a match and takes the human seat, or observes.</summary>
    /// <remarks>
    /// <para>Purpose: The client's one way to begin a match. It shares the map that the caller has loaded.</para>
    /// <para>When to use: On a worker thread, after the map and its terrain are ready.</para>
    /// <para>Expected outcome: A session whose first update is on its way.</para>
    /// <para>Exceptions: Whatever <see cref="LocalMatch.StartAsync"/> throws, such as an argument exception for two humans.</para>
    /// </remarks>
    /// <param name="request">The seats, the seed and the match folder.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="observe">Whether every seat is scripted and this client only watches.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<MatchSession> StartAsync(LocalMatchRequest request, GameMap map, bool observe, CancellationToken cancellationToken)
    {
        LocalMatch match = await LocalMatch.StartAsync(request, map, cancellationToken).ConfigureAwait(false);
        var client = new SeatClient(match.Client);
        try
        {
            if (observe)
            {
                await client.ObserveAsync(null).ConfigureAwait(false);
            }
            else
            {
                await client.ClaimAsync(new SeatId(1)).ConfigureAwait(false);
            }
        }
        catch
        {
            await client.DisposeAsync().ConfigureAwait(false);
            await match.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return new MatchSession(match, client);
    }

    /// <summary>Goes on with a saved match and takes its seat.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the match, then claims the seat of its human player. A match with no human seat is observed.</para>
    /// <para>When to use: In the background, after the file was opened.</para>
    /// <para>Expected outcome: A running session. The match owns the database and disposes it, also when this call fails.</para>
    /// <para>Exceptions: The load's exceptions, such as an argument exception for more than one active human seat.</para>
    /// </remarks>
    /// <param name="load">The opened match and its commanders.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    public static async Task<MatchSession> LoadAsync(LocalMatchLoad load, CancellationToken cancellationToken)
    {
        LocalMatch match = await LocalMatch.LoadAsync(load, cancellationToken).ConfigureAwait(false);
        var client = new SeatClient(match.Client);
        try
        {
            if (match.HumanSeat is { } seat)
            {
                await client.ClaimAsync(seat).ConfigureAwait(false);
            }
            else
            {
                await client.ObserveAsync(null).ConfigureAwait(false);
            }
        }
        catch
        {
            await client.DisposeAsync().ConfigureAwait(false);
            await match.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return new MatchSession(match, client);
    }

    /// <summary>Whether an observer's automatic next turn must wait.</summary>
    /// <remarks>
    /// <para>Purpose: While planning is off and a side has a model, the turns would run through on standing orders alone.</para>
    /// <para>When to use: Each frame while observing.</para>
    /// <para>Expected outcome: True while the models do not plan and some side has a key and a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CommandersWait => !_match.Commanders.PlanningOn && _match.Commanders.AnySideHasModel;

    /// <summary>Whether planning is on for the models.</summary>
    /// <remarks>
    /// <para>Purpose: The Start and Stop button and its sentence read the host's own switch.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: The host's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn => _match.Commanders.PlanningOn;

    /// <summary>Whether a seat has a model and a key, as the host counts them.</summary>
    /// <remarks>
    /// <para>Purpose: Start is on as soon as a change gives a seat both, before the seat's card shows it.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: The host's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnySideHasModel => _match.Commanders.AnySideHasModel;

    /// <summary>Turns planning on when it is off, and off when it is on.</summary>
    /// <remarks>
    /// <para>Purpose: The Start and Stop button. Stopping cancels every running model call and leaves the turn to resolve.</para>
    /// <para>When to use: When the player presses the button.</para>
    /// <para>Expected outcome: The request is queued on the host and never blocks a frame. Starting does nothing when no seat has a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TogglePlanning()
    {
        if (_match.Commanders.PlanningOn)
        {
            _match.Commanders.Stop();
        }
        else if (_match.Commanders.AnySideHasModel)
        {
            _match.Commanders.Start();
        }
    }

    /// <summary>Sets the tool groups and the consultation rule for every commander.</summary>
    /// <remarks>
    /// <para>Purpose: The cells of the Commanders tab. A consultation that is running goes on.</para>
    /// <para>When to use: When the player presses a cell.</para>
    /// <para>Expected outcome: The host applies them from each model-led seat's next consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The ids of the groups that are on.</param>
    /// <param name="events">Whether a consultation follows events.</param>
    public void ChangeTools(System.Collections.Immutable.ImmutableArray<string> groups, bool events) => _match.Commanders.ChangeTools(groups, events);

    /// <summary>Gives a seat another model, key, effort or provider.</summary>
    /// <remarks>
    /// <para>Purpose: The commander's popover during a match. The host stops that seat's running call and plans again when planning is on and the seat has a model and a key. Other seats go on.</para>
    /// <para>When to use: When the player changed one of those fields.</para>
    /// <para>Expected outcome: The request is queued on the host and never blocks a frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="setup">The seat's new setup.</param>
    public void ChangeCommander(SeatId seat, CommanderSetup setup) => _match.Commanders.Change(seat, setup);

    /// <summary>Gives a seat another doctrine or nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Describes the seat without cancelling its planning, as the reference does for a nickname.</para>
    /// <para>When to use: When the player changed one of those fields.</para>
    /// <para>Expected outcome: The request is queued on the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="doctrine">The new doctrine, or null to keep it.</param>
    /// <param name="nickname">The seat's nickname, which the host cleans.</param>
    public void DescribeCommander(SeatId seat, AgentWars.Core.State.SeatDoctrine? doctrine, string? nickname) => _match.Commanders.Describe(seat, doctrine, nickname);

    /// <summary>Sends the options that the player changed.</summary>
    /// <remarks>
    /// <para>Purpose: Apply on the Match tab sends only what changed: the rules, the options for messages and agreements, or both, one after the other.</para>
    /// <para>When to use: When the host seat presses Apply.</para>
    /// <para>Expected outcome: The host answers with new views, or with a refusal that the session reports as a refused request.</para>
    /// <para>Exceptions: None. A failure is logged.</para>
    /// </remarks>
    /// <param name="draft">The values the player chose.</param>
    /// <param name="rules">Whether the rule, the limit or a bonus changed.</param>
    /// <param name="talk">Whether the messages option or an allowance changed.</param>
    public void ChangeOptions(MatchOptionsDraft draft, bool rules, bool talk) => Send(async () =>
    {
        if (rules)
        {
            await _client.ChangeRulesAsync(draft.Rule, draft.Rule == VictoryRule.MostCityHexesAtTurnLimit ? draft.TurnLimit : null, new MatchBonusLevels(draft.Origin, draft.Terrain, draft.Weather, draft.Tech)).ConfigureAwait(false);
        }

        if (talk)
        {
            await _client.ChangeOptionsAsync(draft.AiMessages, draft.Agreements, draft.SightCues).ConfigureAwait(false);
        }
    });

    /// <summary>Reads the next report about a commander.</summary>
    /// <remarks>
    /// <para>Purpose: The cards and the status line follow the host's reports.</para>
    /// <para>When to use: Each frame, from the main thread, until it returns false.</para>
    /// <para>Expected outcome: The oldest report that waits, or false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The report.</param>
    public bool TryReadNews(out CommanderNewsItem? item) => _match.News.TryRead(out item);

    /// <summary>Takes the next update without waiting.</summary>
    /// <remarks>
    /// <para>Purpose: The main thread reads at most one update a frame, or all that are waiting when nothing plays.</para>
    /// <para>When to use: From <c>_Process</c>.</para>
    /// <para>Expected outcome: True with an update, or false when none is waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool TryRead(out ClientUpdate? update) => _client.TryRead(out update);

    /// <summary>Sends Ready with a seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: The host judges the orders and answers with a refusal or a new view.</para>
    /// <para>When to use: When the player presses Ready, or an observer asks for the next turn.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn the orders are for.</param>
    /// <param name="orders">The drafts.</param>
    public void Ready(int turnNumber, OrderSet orders) => Act(() => _client.ReadyAsync(turnNumber, orders));

    /// <summary>Takes Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player edit again.</para>
    /// <para>When to use: When the player presses Un-ready.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    public void Unready(int turnNumber) => Act(() => _client.UnreadyAsync(turnNumber));

    /// <summary>Sends one edit of the seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: A march goes to the host at once as a standing order.</para>
    /// <para>When to use: When a march is given or cancelled.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="edit">The edit.</param>
    public void Edit(int turnNumber, SeatEdit edit) => Act(() => _client.EditAsync(turnNumber, edit));

    /// <summary>Stages a message to a side or to Public.</summary>
    /// <remarks>
    /// <para>Purpose: A message waits at the host until the turn resolves, and the host answers with a new view that holds the draft.</para>
    /// <para>When to use: When the player stages the text of the chat field.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The text.</param>
    public void StageMessage(int turnNumber, SeatId? to, string text) => Act(() => _client.StageMessageAsync(turnNumber, to, text));

    /// <summary>Takes back a staged message.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel and Edit discard the draft that waits for a recipient.</para>
    /// <para>When to use: When the player cancels a staged line or edits it.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    public void CancelMessage(int turnNumber, SeatId? to) => Act(() => _client.CancelMessageAsync(turnNumber, to));

    /// <summary>Asks to observe, from every side or from one seat.</summary>
    /// <remarks>
    /// <para>Purpose: View as in the top bar, and Watch the rest after a knockout.</para>
    /// <para>When to use: When the player picks a view while observing.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat to look at, or null for every side.</param>
    public void Observe(SeatId? viewAs) => Send(() => _client.ObserveAsync(viewAs));

    /// <summary>Answers a battle offer.</summary>
    /// <remarks>
    /// <para>Purpose: The host waits for an observer's answer to every offer.</para>
    /// <para>When to use: When the offer arrives.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that the offer was made for.</param>
    /// <param name="fight">The hex to fight on, or null to decline.</param>
    public void ChooseBattle(int turnNumber, HexCell? fight) => Send(() => _client.ChooseBattleAsync(turnNumber, fight));

    /// <summary>Readies the beat of the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host resolve the beat once every party is ready.</para>
    /// <para>When to use: When the Ready button or the automatic press says so.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that the battle view shows.</param>
    /// <param name="orders">The party's orders for the beat, or null for none.</param>
    public void ReadyBeat(int beat, BeatOrders? orders = null) => Line(() => _client.ReadyBeatAsync(beat, orders));

    /// <summary>Starts a battle on a contested hex during planning.</summary>
    /// <remarks>
    /// <para>Purpose: The battle marker's click.</para>
    /// <para>When to use: When the player clicks a marker.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The contested hex.</param>
    public void StartBattle(HexCell cell) => Line(() => _client.StartBattleAsync(cell));

    /// <summary>Tells the host whether this seat is offered tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: The "Offer tactical battles" setting of the player.</para>
    /// <para>When to use: When the first view is shown and at each change.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="offer">Whether battles are offered.</param>
    public void OfferBattles(bool offer) => Line(() => _client.OfferBattlesAsync(offer));

    /// <summary>Edits a cargo slot in the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding and unloading in a battle reach the host at once and before the Ready that follows.</para>
    /// <para>When to use: When a cargo order of a battle is given.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The battle cell of the carrier.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="unit">The unit to put in the slot, or null to empty it.</param>
    public void EditBattleCargo(HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit) => Line(() => _client.EditBattleCargoAsync(cell, carrier, slot, unit));

    /// <summary>Leaves the battle that this client watches.</summary>
    /// <remarks>
    /// <para>Purpose: Exit Battle.</para>
    /// <para>When to use: When the button is pressed, and when the battle scene cannot be shown.</para>
    /// <para>Expected outcome: The request is on its way, and the host ends the battle for this watcher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ExitBattle() => Line(() => _client.ExitBattleAsync());

    /// <summary>The matches of this program that are still closing.</summary>
    /// <remarks>
    /// <para>Purpose: A quit waits for them, also for a match that the player left just before.</para>
    /// <para>When to use: By <see cref="Close"/> and <see cref="ProgramExit"/>.</para>
    /// <para>Expected outcome: One object for the whole program.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static PendingClosings Closings { get; } = new();

    /// <summary>Stops the match and frees what it holds, without blocking the caller.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match or closing the window must not freeze the window.</para>
    /// <para>When to use: On every way back to the new-game screen and on exit.</para>
    /// <para>Expected outcome: The client and the match are disposed on the thread pool, and <see cref="Closings"/> counts the match until its file is complete. A second call does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        Closings.Run(async () =>
        {
            await _client.DisposeAsync().ConfigureAwait(false);
            await _match.DisposeAsync().ConfigureAwait(false);
        });
    }

    /// <summary>Puts a send at the end of the line of battle requests.</summary>
    /// <remarks>
    /// <para>Purpose: A cargo edit must reach the host before the Ready that follows it, and an order before a marker's click, so these requests and the player's own edits, messages and Ready keep their order.</para>
    /// <para>When to use: By the battle request methods and by <see cref="Act"/>.</para>
    /// <para>Expected outcome: The send starts when the earlier ones have finished. A failure is logged and does not block the next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">The send.</param>
    private void Line(Func<Task> send)
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        _ = _line.EnqueueAsync(send);
    }

    /// <summary>Raised when the player's own request is sent: an order or other edit, a message, Ready or Un-ready.</summary>
    /// <remarks>
    /// <para>Purpose: The Ready that the game presses after a battle leaves a player alone who took over.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each such request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Acted;

    /// <summary>Sends one of the player's own requests and says so.</summary>
    /// <remarks>
    /// <para>Purpose: Raises <see cref="Acted"/> and then sends the request in the order of <see cref="Line"/>.</para>
    /// <para>When to use: For a request that the player made on purpose.</para>
    /// <para>Expected outcome: The request is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">Sends the request.</param>
    private void Act(Func<Task> send)
    {
        Acted?.Invoke();
        Line(send);
    }

    /// <summary>Starts a request that needs no order.</summary>
    /// <remarks>
    /// <para>Purpose: The requests whose order does not matter go out at once on the thread pool.</para>
    /// <para>When to use: By the request methods that need no order.</para>
    /// <para>Expected outcome: The request is on its way. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="send">The send.</param>
    private void Send(Func<Task> send)
    {
        if (Volatile.Read(ref _closed) != 0)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await send().ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Error(exception, "A request to the match failed");
            }
        });
    }
}
