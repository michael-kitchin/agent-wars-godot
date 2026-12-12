using AgentWars.Core.Commanders;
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
    /// <para>Purpose: Turns a hang into a failure.</para>
    /// <para>When to use: Used by the constructor.</para>
    /// <para>Expected outcome: Thirty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(30);

    /// <summary>Cancels everything when the limit passes or the test ends.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every wait bounded.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: A source that is cancelled by the limit or by disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancellation = new(TestLimit);

    /// <summary>How clients reach the session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the same tests run over each transport.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITestTopology _topology;

    /// <summary>Cancels only the session, so a test can check what clients see when the host stops.</summary>
    /// <remarks>
    /// <para>Purpose: Separates stopping the host from the limit that bounds the client's waits.</para>
    /// <para>When to use: Used by <see cref="CancelAsync"/> and by disposal.</para>
    /// <para>Expected outcome: Linked to the test limit, so the limit also stops the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _sessionStop;

    /// <summary>Starts a session for the seat code and runs it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a test a running match.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The session is running when it returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">One letter for each seat in order: H for human, A for AI.</param>
    /// <param name="turnLimit">The number of turns to play.</param>
    /// <param name="seed">The seed of the random source.</param>
    /// <param name="topology">How clients reach the session, or null for in process.</param>
    /// <param name="commander">The commander for AI seats, or null for a quick scripted one.</param>
    public SessionTestHarness(string seatCode, int turnLimit = 10, uint seed = 1, ITestTopology? topology = null, ICommander? commander = null)
    {
        Seats = SeatsFor(seatCode);
        _topology = topology ?? new InProcessTopology();
        var pool = new CommanderPool(commander ?? new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromMilliseconds(commander is null ? 5000 : 100));
        Session = new HostSession(Seats, turnLimit, pool, new SeededRandomSource(seed));
        _topology.Start(Session, Token);
        _sessionStop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Running = Task.Run(() => Session.RunAsync(_sessionStop.Token));
    }

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test name seats and kinds.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatList Seats { get; }

    /// <summary>The session under test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test attach custom transports.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Set once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostSession Session { get; }

    /// <summary>The running match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test await the final state.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: Completes when the match ends or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<GameState> Running { get; }

    /// <summary>The test's cancellation token.</summary>
    /// <remarks>
    /// <para>Purpose: Passed to every wait.</para>
    /// <para>When to use: Read by tests.</para>
    /// <para>Expected outcome: Cancelled by the limit or by disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>Builds a seat list from a code such as HAH.</summary>
    /// <remarks>
    /// <para>Purpose: Writes seat lists in one short string.</para>
    /// <para>When to use: Called by tests and the constructor.</para>
    /// <para>Expected outcome: A seat list with one seat for each letter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">H for human, A for AI, in seat order.</param>
    public static SeatList SeatsFor(string seatCode) =>
        SeatList.Create(seatCode.Select(letter => letter == 'H' ? SeatKind.Human : SeatKind.Ai));

    /// <summary>Connects a new client transport.</summary>
    /// <remarks>
    /// <para>Purpose: The base of the helpers below.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The client's end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<ITransport<ClientMessage, HostMessage>> ConnectAsync() => _topology.ConnectAsync(Token);

    /// <summary>Connects a client that a test drives by hand.</summary>
    /// <remarks>
    /// <para>Purpose: Used for requests the scripted player never sends.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The client, not yet seated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task<TestClient> ConnectClientAsync() => new(await ConnectAsync(), Token);

    /// <summary>Connects a client and claims a seat for it.</summary>
    /// <remarks>
    /// <para>Purpose: The common start of a hand-driven test.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: The seated client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat to claim.</param>
    public async Task<TestClient> ConnectSeatedClientAsync(int seatNumber)
    {
        TestClient client = await ConnectClientAsync();
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seatNumber)));
        return client;
    }

    /// <summary>Starts a scripted player for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Plays a human seat to the end of the match.</para>
    /// <para>When to use: Called by tests.</para>
    /// <para>Expected outcome: A task with the player's final view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatNumber">The seat to claim.</param>
    public async Task<SeatView> PlayAsync(int seatNumber) =>
        await ScriptedPlayer.PlayAsync(await ConnectAsync(), new SeatId(seatNumber), Token);

    /// <summary>Cancels the session and every wait without disposing the harness.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check what the session and its clients do on cancellation.</para>
    /// <para>When to use: In tests of cancellation.</para>
    /// <para>Expected outcome: The session's run ends with a cancellation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task CancelAsync() => _sessionStop.CancelAsync();

    /// <summary>Cancels everything and waits for the session to stop.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing running after a test.</para>
    /// <para>When to use: Called by <c>await using</c>.</para>
    /// <para>Expected outcome: The session has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _sessionStop.CancelAsync();
        await ((Task)Running).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _topology.DisposeAsync();
        await _cancellation.CancelAsync();
        _sessionStop.Dispose();
        _cancellation.Dispose();
    }
}
