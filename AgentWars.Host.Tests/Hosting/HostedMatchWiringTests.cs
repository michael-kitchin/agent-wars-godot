using System.Collections.Concurrent;
using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests that the host's consult and full-detail choices reach a match that a lobby starts.</summary>
/// <remarks>
/// <para>Purpose: A dedicated host's file and the client's <c>full-detail=</c> choose them for the matches that the host's lobby starts, as <c>--consult</c> and <c>--full-detail</c> do for the console. They had no effect on such a match.</para>
/// <para>When to use: Run them after a change to the hosted match plan, its builder or the commander wiring.</para>
/// <para>Expected outcome: A plan with full detail on logs the warning when its match is built and a plan without it does not, and the consult mode of a plan reaches the led seats and the commander options.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class HostedMatchWiringTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>The line that tells that a match file will hold every prompt, reply and draw.</summary>
    private const string Warning = "Full detail is on";

    /// <summary>Keeps the log lines of a test.</summary>
    private readonly Sink _sink = new();

    /// <inheritdoc />
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A consult mode of the request reaches every led seat and the options that later changes use.</summary>
    [Fact]
    public void TheConsultModeReachesTheLedSeatsAndTheCommanderOptions()
    {
        using var shelf = new ModelShelf();
        var setup = new CommanderSetup(new ApiKey("test-key-wiring"), "test/alpha", null, ProviderSort.Throughput);
        var request = new LocalMatchRequest([], 1, null) { Commanders = [null, setup], Models = shelf, Consult = ConsultMode.EveryTurn };
        SeatList seats = SeatList.Create([SeatKind.Human, SeatKind.Ai]);
        var board = new CommanderStatusBoard(null, TimeProvider.System);

        Assert.Equal(ConsultMode.EveryTurn, LocalSessions.LedSeats(request, seats, board)!.Single().Value.Mode);
        Assert.Equal(ConsultMode.EveryTurn, LocalSessions.CommanderOptionsOf(request, seats, board).Mode);
        Assert.Equal(ConsultMode.Events, LocalSessions.LedSeats(request with { Consult = ConsultMode.Events }, seats, board)!.Single().Value.Mode);
    }

    /// <summary>Full detail on a plan is announced when the lobby's match is built, and off it stays silent.</summary>
    /// <param name="on">Whether the plan asks for full detail.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FullDetailOfThePlanIsAnnouncedWhenTheMatchIsBuilt(bool on)
    {
        GameLog.Configure(LogLevel.Info, _sink);
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA", plan: rig.Plan(turns: 2) with { FullDetail = on }));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);

        Assert.Equal(on, _sink.Lines.Any(line => line.Contains(Warning, StringComparison.Ordinal)));
    }

    /// <summary>A log that keeps its lines.</summary>
    private sealed class Sink : ILogSink
    {
        /// <summary>The lines.</summary>
        private readonly ConcurrentQueue<string> _lines = new();

        /// <summary>A copy of the lines so far.</summary>
        public IReadOnlyList<string> Lines => [.. _lines];

        /// <summary>Keeps a line.</summary>
        public void Write(LogLevel level, string line) => _lines.Enqueue(line);
    }
}
