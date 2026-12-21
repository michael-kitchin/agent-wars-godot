using AgentWars.Core.Commanders;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>Sets up a host session and its clients for a test, and tears everything down.</summary>
/// <remarks>
/// <para>Purpose: Shares the setup of every session test. Every wait is bound by one timeout, so a fault cannot hang the run.</para>
/// <para>When to use: Make one for each test with <c>await using</c>.</para>
/// <para>Expected outcome: A running session and helpers to connect clients and players.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SessionTestHarness : IAsyncDisposable
{
    /// <summary>The longest any test may take.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a hang into a failure. It is far above the time any test needs, because a busy check machine can pause for many seconds.</para>
    /// <para>When to use: When the harness makes its cancellation source.</para>
    /// <para>Expected outcome: Five minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan TestLimit = TimeSpan.FromMinutes(5);

    /// <summary>How long a cancelled session may take to stop.</summary>
    /// <remarks>
    /// <para>Purpose: Long enough for a slow check machine, so that only a session that ignores the stop fails.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: One minute.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan StopLimit = TimeSpan.FromMinutes(1);

    /// <summary>How long a commander may take, unless the test is about that limit.</summary>
    /// <remarks>
    /// <para>Purpose: A late plan is replaced by an empty one, so a short limit fails a test on a machine that pauses. A busy check machine needed more than 100 ms for a plan that takes no time.</para>
    /// <para>When to use: When a test gives no deadline of its own.</para>
    /// <para>Expected outcome: Twenty seconds, below <see cref="TestLimit"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan DefaultCommanderDeadline = TimeSpan.FromSeconds(20);

    /// <summary>Cancels everything when the limit passes or the test ends.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds every wait of a test.</para>
    /// <para>When to use: Through <see cref="Token"/>.</para>
    /// <para>Expected outcome: Cancelled by the limit or by disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancellation = new(TestLimit);

    /// <summary>How clients reach the session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the same tests run over each transport.</para>
    /// <para>When to use: Through <see cref="ConnectAsync"/>.</para>
    /// <para>Expected outcome: In process unless the test chose another one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITestTopology _topology;

    /// <summary>Cancels only the session, so a test can check what clients see when the host stops.</summary>
    /// <remarks>
    /// <para>Purpose: Stops the host while the test can still wait to see what its clients receive.</para>
    /// <para>When to use: Through <see cref="CancelAsync"/> and by disposal.</para>
    /// <para>Expected outcome: Linked to the test limit, so the limit also stops the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _sessionStop;

    /// <summary>The session's clock, when the test gave one.</summary>
    /// <remarks>
    /// <para>Purpose: A session that is cancelled gives its socket clients a short grace period on this clock, and a manual clock never ends it by itself.</para>
    /// <para>When to use: By <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Null when the session runs on the real clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TimeProvider? _time;

    /// <summary>Starts a session for the seat code and runs it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a running match with its own store, clients and limits.</para>
    /// <para>When to use: At the start of each session test, with <c>await using</c>.</para>
    /// <para>Expected outcome: The session is running when it returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="seatCode">One letter for each seat in order: H for human, A for AI.</param>
    /// <param name="turnLimit">The number of turns to play.</param>
    /// <param name="seed">The seed of the match.</param>
    /// <param name="topology">How clients reach the session, or null for in process.</param>
    /// <param name="commander">The commander for AI seats, or null for a quick scripted one.</param>
    /// <param name="prepare">Changes the opening state before the session starts, or null to leave it.</param>
    /// <param name="waitsForObserver">True for a match that waits for an observer once no human plays.</param>
    /// <param name="hostSeat">The number of the seat whose holder may change the options, or none.</param>
    /// <param name="isLoaded">Whether the session counts as one that was loaded from a match file.</param>
    /// <param name="store">A store to use in place of <see cref="Store"/>, or null.</param>
    /// <param name="detail">The full detail choice, or null. With it the run keeps every random draw, and the opening is made from sources of its own.</param>
    /// <param name="loaded">The state of a match that was loaded from a file, which is used as it is without making an opening first, or null.</param>
    /// <param name="models">The seats that a model leads and the calls that answer for them, or null for scripted commanders only.</param>
    /// <param name="commanderDeadline">How long a commander may take, or null for a limit that should never pass. Give a short one only to test a commander that is late.</param>
    /// <param name="time">The clock of the session, or null for the real one. Give a manual clock to test what depends on time.</param>
    public SessionTestHarness(GameMap map, string seatCode, int turnLimit = 10, uint seed = 1, ITestTopology? topology = null, ICommander? commander = null, Func<MatchState, MatchState>? prepare = null, TimeSpan? commanderDeadline = null, bool waitsForObserver = false, int? hostSeat = null, bool isLoaded = false, AgentWars.Core.Storage.IMatchStore? store = null, AgentWars.Host.Recording.FullDetail? detail = null, MatchState? loaded = null, ModelPlay? models = null, TimeProvider? time = null, Func<SessionOptions, SessionOptions>? configure = null)
    {
        Map = map;
        Seats = SeatsFor(seatCode);
        _topology = topology ?? new InProcessTopology();
        var pool = new CommanderPool(commander ?? new ScriptedCommander(TimeSpan.FromMilliseconds(1)), commanderDeadline ?? DefaultCommanderDeadline);
        IRandomSources random = AgentWars.Host.Recording.FullDetail.SourcesFor(detail);
        // With full detail the opening is made from sources of its own, so that its draws are not kept as the first draws of the run.
        MatchState opening = loaded ?? new HostedMatch(map, Seats, seed, detail is null ? random : new SeededRandomSources()).State;
        Match = new HostedMatch(map, loaded is null ? prepare?.Invoke(opening) ?? opening : opening, random);
        var options = new SessionOptions(turnLimit, models?.Seats(Seats), waitsForObserver) { Commanders = models?.Options() ?? new AgentWars.Host.Commanders.CommanderOptions(), HostSeat = hostSeat is { } host ? new SeatId(host) : null, IsLoaded = isLoaded, Detail = detail, Time = time ?? TimeProvider.System, Players = (_topology as GateTopology)?.Register };
        Session = new HostSession(Seats, configure?.Invoke(options) ?? options, pool, Match, store ?? Store);
        _topology.Start(Session, Token);
        _sessionStop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        _time = time;
        Running = Task.Run(() => Session.RunAsync(_sessionStop.Token));
    }

    /// <summary>The map of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test build legal moves and run scripted players on the same map.</para>
    /// <para>When to use: When a test needs the map.</para>
    /// <para>Expected outcome: The map the harness was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; }

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a test the seats that were made from its seat code.</para>
    /// <para>When to use: When a test needs a seat's kind or ID.</para>
    /// <para>Expected outcome: The seats in the order of the code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatList Seats { get; }

    /// <summary>The match that the session plays.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read what only the host knows, such as the drafts that no view shows.</para>
    /// <para>When to use: In tests of what the host stores. Never change it.</para>
    /// <para>Expected outcome: The live match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal HostedMatch Match { get; }

    /// <summary>The store that the session writes to.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see which states the session stored, with no file.</para>
    /// <para>When to use: After the match has ended.</para>
    /// <para>Expected outcome: The opening state first, then one for each resolved turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingMatchStore Store { get; } = new();

    /// <summary>The session under test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test attach its own transport.</para>
    /// <para>When to use: When the topology's clients are too well behaved for the test.</para>
    /// <para>Expected outcome: A session that is already running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostSession Session { get; }

    /// <summary>The running match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test await the final state.</para>
    /// <para>When to use: After the players have started, or to check a cancellation.</para>
    /// <para>Expected outcome: Completes when the match ends or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<MatchState> Running { get; }

    /// <summary>The test's cancellation token.</summary>
    /// <remarks>
    /// <para>Purpose: Passed to every wait.</para>
    /// <para>When to use: For every wait in a test.</para>
    /// <para>Expected outcome: Cancelled by the limit or by disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>Builds a seat list from a code such as HAH.</summary>
    /// <remarks>
    /// <para>Purpose: Writes seat lists in one short string.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A seat list with one seat for each letter.</para>
    /// </remarks>
    /// <param name="seatCode">H for human, A for AI, in seat order.</param>
    /// <exception cref="ArgumentException">The code does not have two to six letters.</exception>
    public static SeatList SeatsFor(string seatCode) =>
        SeatList.Create(seatCode.Select(letter => letter == 'H' ? SeatKind.Human : SeatKind.Ai));

    /// <summary>Connects a new client transport.</summary>
    /// <remarks>
    /// <para>Purpose: Hides which transport the test runs over.</para>
    /// <para>When to use: By the helpers below, or when a test needs the bare transport.</para>
    /// <para>Expected outcome: The client's end.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public Task<ITransport<ClientMessage, HostMessage>> ConnectAsync() => _topology.ConnectAsync(Token);

    /// <summary>Connects a client that a test drives by hand.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test send requests that the scripted player never sends.</para>
    /// <para>When to use: When the claim itself is under test.</para>
    /// <para>Expected outcome: The client, not yet seated.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TestClient> ConnectClientAsync() => new(await ConnectAsync(), Token) { Explain = () => SessionEnd.Describe(Running) };

    /// <summary>Connects a client that the host's own process made.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat, the local observer may change the options, and a client from a socket may not.</para>
    /// <para>When to use: When a test checks that right.</para>
    /// <para>Expected outcome: The client, not yet seated, whose connection is marked local.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TestClient> ConnectLocalClientAsync()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await Session.AttachAsync(connection.HostEnd, Token, true);
        return new TestClient(connection.ClientEnd, Token);
    }

    /// <summary>Waits until a condition holds.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for a state, not for a time.</para>
    /// <para>When to use: When a case needs the host to have moved on.</para>
    /// <para>Expected outcome: Returns when the condition is true, or throws when the case's token ends.</para>
    /// <para>Exceptions: An operation canceled exception when the token ends first.</para>
    /// </remarks>
    /// <param name="condition">The condition.</param>
    public async Task WaitUntilAsync(Func<bool> condition)
    {
        while (!condition())
        {
            Token.ThrowIfCancellationRequested();
            await Task.Delay(10, Token);
        }
    }

    /// <summary>Connects a client and claims a seat for it.</summary>
    /// <remarks>
    /// <para>Purpose: The common start of a hand-driven test.</para>
    /// <para>When to use: When a test needs a seated client and the claim is not what it checks.</para>
    /// <para>Expected outcome: The client, with its claim sent. Wait for a view to know that the host has accepted it.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat to claim.</param>
    /// <exception cref="IOException">The host closed the connection.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<TestClient> ConnectSeatedClientAsync(int seatNumber)
    {
        TestClient client = await ConnectClientAsync();
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seatNumber)));
        return client;
    }

    /// <summary>Starts a scripted player for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Plays a human seat to the end of the match.</para>
    /// <para>When to use: For each human seat the test does not drive by hand.</para>
    /// <para>Expected outcome: A task with the player's final view.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat to claim.</param>
    /// <exception cref="InvalidOperationException">The host rejected the player.</exception>
    /// <exception cref="IOException">The connection ended before the match did.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<MatchView> PlayAsync(int seatNumber) =>
        await ScriptedPlayer.PlayAsync(await ConnectAsync(), new SeatId(seatNumber), _ => Map, Token);

    /// <summary>Finds the phase of one seat in a view update.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the conditions that tests wait for short.</para>
    /// <para>When to use: In any test that waits for a seat to be vacant, planning or ready.</para>
    /// <para>Expected outcome: The phase every client sees for the seat.</para>
    /// </remarks>
    /// <param name="update">The view update a client received.</param>
    /// <param name="seatNumber">The seat to look up.</param>
    /// <exception cref="InvalidOperationException">The match has no such seat.</exception>
    public static SeatPhase PhaseOf(SeatViewUpdate update, int seatNumber) =>
        update.Seats.Single(status => status.Seat.Number == seatNumber).Phase;

    /// <summary>Cancels the session only, not the waits of the test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check what the clients see when the host stops.</para>
    /// <para>When to use: In tests of cancellation.</para>
    /// <para>Expected outcome: The session's run ends with a cancellation, while waits on <see cref="Token"/> go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task CancelAsync() => _sessionStop.CancelAsync();

    /// <summary>Cancels everything and waits for the session to stop.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing running after a test.</para>
    /// <para>When to use: By <c>await using</c>, at the end of each test.</para>
    /// <para>Expected outcome: The session has ended. A session that runs on after the stop would write to the shared log during later tests, so it fails the test that started it.</para>
    /// <para>Exceptions: <see cref="TimeoutException"/> when the session is still running a minute after the stop.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _sessionStop.CancelAsync();
        while (_time is AgentWars.Core.Tests.Support.ManualTimeProvider clock && !Running.IsCompleted)
        {
            // The close of a cancelled session waits on its own clock for a client that has not closed, so a manual clock is moved until the session is done.
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(Running, Task.Delay(TimeSpan.FromMilliseconds(20)));
        }

        await ((Task)Running).WaitAsync(StopLimit).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        bool stopped = Running.IsCompleted;
        await _topology.DisposeAsync();
        await _cancellation.CancelAsync();
        _sessionStop.Dispose();
        _cancellation.Dispose();
        if (!stopped)
        {
            throw new TimeoutException("The session was still running a minute after it was cancelled.");
        }
    }
}
