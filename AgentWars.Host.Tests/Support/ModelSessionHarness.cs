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
    private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(60));

    private readonly CancellationTokenSource _stop;

    private readonly InProcessTopology _topology = new();

    public ModelSessionHarness(GameMap map, string seatCode, FakeModelCalls calls, int turnLimit = 3, Func<MatchState, MatchState>? prepare = null, ConsultMode mode = ConsultMode.EveryTurn)
    {
        Seats = SessionTestHarness.SeatsFor(seatCode);
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(map, Seats, 1, random).State;
        Match = new HostedMatch(map, prepare?.Invoke(opening) ?? opening, random);
        var settings = new ConsultSettings();
        var model = new SeatModel(new ApiKey("test-key-not-real"), "test/model", null, ProviderSort.Throughput);
        Dictionary<SeatId, ModelSeat> led = Seats.Seats.Where(seat => seat.Kind == SeatKind.Ai)
            .ToDictionary(seat => seat.Id, _ => new ModelSeat(new ModelCommander(calls, model, settings), mode));
        var pool = new CommanderPool(new ScriptedCommander(TimeSpan.FromMilliseconds(1)), TimeSpan.FromSeconds(20));
        Session = new HostSession(Seats, turnLimit, pool, Match, Store, led);
        _topology.Start(Session, Token);
        _stop = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Running = Task.Run(() => Session.RunAsync(_stop.Token));
    }

    public SeatList Seats { get; }

    public HostedMatch Match { get; }

    public RecordingMatchStore Store { get; } = new();

    public HostSession Session { get; }

    public Task<MatchState> Running { get; }

    public CancellationToken Token => _cancellation.Token;

    public async Task<TestClient> ConnectSeatedClientAsync(int seatNumber)
    {
        ITransport<ClientMessage, HostMessage> transport = await _topology.ConnectAsync(Token);
        var client = new TestClient(transport, Token);
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seatNumber)));
        return client;
    }

    public Task StopAsync() => _stop.CancelAsync();

    public async Task WaitUntilAsync(Func<bool> condition)
    {
        while (!condition())
        {
            Token.ThrowIfCancellationRequested();
            await Task.Delay(10, Token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await ((Task)Running).WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await _topology.DisposeAsync();
        await _cancellation.CancelAsync();
        _stop.Dispose();
        _cancellation.Dispose();
    }
}
