using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A session in which a model leads the AI seats named by a test.</summary>
/// <remarks>
/// <para>Purpose: Runs the host's loop with a fake model service, so a test can hold, fail or answer the model while humans act. It leaves <see cref="SessionTestHarness"/> as it is.</para>
/// <para>When to use: Make one for each test, and dispose it at the end.</para>
/// <para>Expected outcome: The session runs on its own task. Disposing stops it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ModelSessionHarness : IAsyncDisposable
{
    /// <summary>The five minute limit of a test.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a stuck test from hanging the run.</para>
    /// <para>When to use: Its token is the harness's token.</para>
    /// <para>Expected outcome: A source that cancels after five minutes or when the harness is disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromMinutes(5));

    /// <summary>The session's clock when the test gave one, which the disposal moves until the session has closed.</summary>
    private readonly TimeProvider? _time;

    /// <summary>The source that stops the session on request.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test stop the session while the time limit still runs.</para>
    /// <para>When to use: Cancelled by <see cref="StopAsync"/> and when the harness is disposed.</para>
    /// <para>Expected outcome: A source linked to the harness's token.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly CancellationTokenSource _stop;

    /// <summary>The in-process connection point of the session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets test clients connect without sockets.</para>
    /// <para>When to use: Started with the session, and used to connect clients.</para>
    /// <para>Expected outcome: The topology that the session listens on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITestTopology _topology;

    /// <summary>Builds the match and the session, and starts running it.</summary>
    /// <remarks>
    /// <para>Purpose: Seats the code's seats, leads each AI seat with a model commander on the fake service, and runs the session on its own task.</para>
    /// <para>When to use: Once for each test.</para>
    /// <para>Expected outcome: A running session whose AI seats are led by a model and whose store records each state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map to play on.</param>
    /// <param name="seatCode">One letter for each seat, as <see cref="SessionTestHarness"/> reads it. A match without a human seat waits for an observer, as the client's own matches do.</param>
    /// <param name="calls">The fake service that answers the model.</param>
    /// <param name="setup">What differs from the usual session, or none to keep the defaults.</param>
    public ModelSessionHarness(GameMap map, string seatCode, AgentWars.Core.Consultations.IModelCalls calls, ModelSessionSetup? setup = null)
    {
        ModelSessionSetup chosen = setup ?? new ModelSessionSetup();
        _topology = chosen.Topology ?? new InProcessTopology();
        Seats = SessionTestHarness.SeatsFor(seatCode);
        AgentWars.Core.Randomness.IRandomSources random = AgentWars.Host.Recording.FullDetail.SourcesFor(chosen.Detail);
        MatchState opening = new HostedMatch(map, Seats, 1, random).State;
        Match = new HostedMatch(map, chosen.Prepare?.Invoke(opening) ?? opening, random);
        var settings = new ConsultSettings { Messages = chosen.Messages };
        var board = chosen.News is null ? null : new AgentWars.Host.Commanders.CommanderStatusBoard(chosen.News, chosen.Time ?? TimeProvider.System);
        Board = board;
        var model = new SeatModel(new ApiKey(chosen.Key ?? "test-key-not-real"), "test/model", null, ProviderSort.Throughput);
        Dictionary<SeatId, ModelSeat> led = Seats.Seats.Where(seat => chosen.LedSeats is null ? seat.Kind == SeatKind.Ai : chosen.LedSeats.Contains(seat.Id.Number))
            .ToDictionary(seat => seat.Id, seat => new ModelSeat(new ModelCommander(calls, model, settings, null, board is null ? null : new AgentWars.Host.Commanders.SeatWatcher(seat.Id, board)), chosen.Mode));
        var pool = new CommanderPool(chosen.Commander ?? new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromSeconds(20));
        _time = chosen.Time;
        Session = new HostSession(Seats, new SessionOptions(chosen.TurnLimit, led, chosen.WaitsForObserver ?? Seats.Seats.All(seat => seat.Kind == SeatKind.Ai)) { IsLoaded = chosen.IsLoaded, StandIn = chosen.StandIn, Detail = chosen.Detail, Time = chosen.Time ?? TimeProvider.System, HostSeat = chosen.HostSeat is { } host ? new SeatId(host) : null, Commanders = new AgentWars.Host.Commanders.CommanderOptions { Mode = chosen.Mode, Calls = calls, PlanningOn = chosen.PlanningOn, Board = board, Setups = chosen.Setups } }, pool, Match, Store);
        _topology.Start(Session, Token);
        _stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Running = Task.Run(() => Session.RunAsync(_stop.Token));
    }

    /// <summary>The commanders' status board, or null when the setup gave no news queue.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change a status, as a consultation does, and see what the clients are told.</para>
    /// <para>When to use: Read by the tests of the status feed.</para>
    /// <para>Expected outcome: The board that the session reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal AgentWars.Host.Commanders.CommanderStatusBoard? Board { get; }

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the test which seats exist.</para>
    /// <para>When to use: Read by tests that need a seat's identity.</para>
    /// <para>Expected outcome: The seat list made from the seat code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatList Seats { get; }

    /// <summary>The match that the session runs.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test look at the live state.</para>
    /// <para>When to use: Read while the session runs.</para>
    /// <para>Expected outcome: The hosted match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostedMatch Match { get; }

    /// <summary>The store that records every saved state.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the state after the turn that was played.</para>
    /// <para>When to use: Read after the session has moved on.</para>
    /// <para>Expected outcome: The recording store, whose states are in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingMatchStore Store { get; } = new();

    /// <summary>The session under test.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the test access to the host loop.</para>
    /// <para>When to use: Read by tests that act on the session itself.</para>
    /// <para>Expected outcome: The session that runs on <see cref="Running"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostSession Session { get; }

    /// <summary>The task of the running session.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that the session ended.</para>
    /// <para>When to use: Awaited after the session is stopped.</para>
    /// <para>Expected outcome: A task that completes with the final state when the session ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task<MatchState> Running { get; }

    /// <summary>The token of the test's time limit.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds every wait of the test.</para>
    /// <para>When to use: Passed to the clients and waits.</para>
    /// <para>Expected outcome: A token that cancels after five minutes or on disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CancellationToken Token => _cancellation.Token;

    /// <summary>Connects a client that claims no seat.</summary>
    /// <remarks>
    /// <para>Purpose: An observer has no seat to claim.</para>
    /// <para>When to use: By tests that observe, and by <see cref="ConnectSeatedClientAsync"/>.</para>
    /// <para>Expected outcome: The client, not yet seated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task<TestClient> ConnectClientAsync() => new(await _topology.ConnectAsync(Token), Token) { Explain = () => SessionEnd.Describe(Running) };

    /// <summary>Connects a client that the host takes as the local observer.</summary>
    /// <remarks>
    /// <para>Purpose: Only the local observer may press Ready for a battle between AI sides.</para>
    /// <para>When to use: In a test that watches such a battle.</para>
    /// <para>Expected outcome: A client with no seat, attached as local.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async Task<TestClient> ConnectLocalClientAsync()
    {
        InProcessConnection connection = InProcessConnection.Create();
        await Session.AttachAsync(connection.HostEnd, Token, true);
        return new TestClient(connection.ClientEnd, Token) { Explain = () => SessionEnd.Describe(Running) };
    }

    /// <summary>Connects a client and claims a seat for it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test play the human seat.</para>
    /// <para>When to use: Once for each human seat, after the harness is made.</para>
    /// <para>Expected outcome: A client that has sent its claim for the seat.</para>
    /// </remarks>
    /// <param name="seatNumber">The number of the seat to claim.</param>
    /// <exception cref="OperationCanceledException">The test's time limit passed.</exception>
    public async Task<TestClient> ConnectSeatedClientAsync(int seatNumber)
    {
        TestClient client = await ConnectClientAsync();
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seatNumber)));
        return client;
    }

    /// <summary>Stops the session without disposing the harness.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check what the session does on a stop.</para>
    /// <para>When to use: In the test of a stop while the model is held.</para>
    /// <para>Expected outcome: A task that completes once the stop was signalled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task StopAsync() => _stop.CancelAsync();

    /// <summary>Waits until a condition holds, checking every 10 milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for the session to reach a point without sleeping for a fixed time.</para>
    /// <para>When to use: Before asserts that depend on the session's progress.</para>
    /// <para>Expected outcome: Returns once the condition is true.</para>
    /// </remarks>
    /// <param name="condition">The condition to wait for.</param>
    /// <exception cref="OperationCanceledException">The test's time limit passed before the condition held.</exception>
    public async Task WaitUntilAsync(Func<bool> condition)
    {
        while (!condition())
        {
            Token.ThrowIfCancellationRequested();
            await Task.Delay(10, Token);
        }
    }

    /// <summary>Stops the session, waits up to a minute for it, and frees what the harness holds.</summary>
    /// <remarks>
    /// <para>Purpose: Cleans up after each test, so no task outlives it. A session that runs on after the stop would write to the shared log during later tests, so it fails the test that started it.</para>
    /// <para>When to use: At the end of the test, through <c>await using</c>.</para>
    /// <para>Expected outcome: The session is stopped and the topology and the sources are disposed. A failure of the session task is ignored.</para>
    /// <para>Exceptions: <see cref="TimeoutException"/> when the session is still running a minute after the stop.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        while (_time is AgentWars.Core.Tests.Support.ManualTimeProvider clock && !Running.IsCompleted)
        {
            // The close of a session waits on its own clock for a client that has not closed, so a manual clock is moved until the session is done.
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(Running, Task.Delay(TimeSpan.FromMilliseconds(20)));
        }

        await ((Task)Running).WaitAsync(TimeSpan.FromMinutes(1)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        bool stopped = Running.IsCompleted;
        await _topology.DisposeAsync();
        await _cancellation.CancelAsync();
        _stop.Dispose();
        _cancellation.Dispose();
        if (!stopped)
        {
            throw new TimeoutException("The session was still running a minute after it was cancelled.");
        }
    }
}
