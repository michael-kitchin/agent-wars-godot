using System.Collections.Concurrent;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Tests that a party hears why its beat was refused as the beat resolved.</summary>
/// <remarks>
/// <para>Purpose: The host checks orders when they arrive, but the rules can still refuse the beat as a whole when it resolves. The party whose orders were taken back must be told, or its Ready would unlock with no word.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class BeatRefusalsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Starts a battle and commits orders for the human that the rules refuse at resolution.</summary>
    /// <remarks>
    /// <para>Purpose: A commit that bypasses the request check stands for a state that changed between the request and the resolution.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The match with both parties committed and the beat ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="goodOrders">Whether the human's orders are valid.</param>
    private HostedMatch Committed(bool goodOrders)
    {
        HostedMatch match = BattleScenes.Match(maps.Map, "HA", HumansVersusAi, 1, 2);
        Assert.False(match.Resolve(match.State.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty)));
        Assert.Null(match.Battles.Answer(new SeatId(1), BattleScenes.Hex(maps.Map)));
        SubUnitId ghost = new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 999), 1);
        SubUnit own = match.State.Battle!.SubUnits.First(unit => unit.Owner == Owner.Of(new SeatId(1)));
        BeatOrders orders = goodOrders ? BeatOrders.None : BeatOrders.None with { Moves = [new BeatMove(ghost, own.Cell)] };
        Assert.Null(match.Battles.CommitBeat(new SeatId(1), orders));
        Assert.Null(match.Battles.CommitBeat(new SeatId(2), BeatOrders.None));
        return match;
    }

    /// <summary>Resolves the beat and sends what the refusal code sends, to a client that records it.</summary>
    /// <param name="match">The match.</param>
    private static async Task<List<HostMessage>> SendAsync(HostedMatch match)
    {
        var received = new ConcurrentQueue<HostMessage>();
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var connection = new ClientConnection(new RecordingTransport(received, finished), _ => Task.CompletedTask);
        connection.Start();
        var claims = new SeatClaims(new SessionSeats(SeatList.Create(SeatKind.Human, SeatKind.Ai)));
        Assert.Null(claims.TryClaim(connection, new SeatId(1)));
        SeatId[] humansWithPlan = [new SeatId(1)];

        BeatStep step = match.Battles.ResolveBeat();
        BeatRefusals.Send(claims, match.Battles, humansWithPlan, step);
        connection.Send(new RequestRejected(RejectionReason.UnknownSeat, "sentinel"));
        await finished.Task.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);
        return [.. received];
    }

    /// <summary>A party whose orders were taken back is told the rules' text.</summary>
    [Fact]
    public async Task APartyWhoseOrdersWereRefusedAtResolutionIsToldWhy()
    {
        HostedMatch match = Committed(goodOrders: false);

        List<HostMessage> messages = await SendAsync(match);

        RequestRejected told = Assert.IsType<RequestRejected>(messages[0]);
        Assert.Equal(RejectionReason.InvalidOrders, told.Reason);
        Assert.False(string.IsNullOrEmpty(told.Detail));
        Assert.False(match.Battles.HasPlan(new SeatId(1)));
        Assert.Equal("sentinel", Assert.IsType<RequestRejected>(messages[1]).Detail);
    }

    /// <summary>A beat that resolved normally tells nobody anything.</summary>
    [Fact]
    public async Task ABeatThatResolvedTellsNobodyAnything()
    {
        HostedMatch match = Committed(goodOrders: true);

        List<HostMessage> messages = await SendAsync(match);

        Assert.Equal("sentinel", Assert.IsType<RequestRejected>(Assert.Single(messages)).Detail);
    }

    /// <summary>A transport that keeps what the host sends and signals the sentinel.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the messages that a connection wrote.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: Messages are kept in order. Receiving waits until the connection is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class RecordingTransport(ConcurrentQueue<HostMessage> received, TaskCompletionSource finished) : ITransport<HostMessage, ClientMessage>
    {
        /// <summary>Keeps a message and signals when the sentinel arrives.</summary>
        /// <param name="message">The message.</param>
        /// <param name="cancellationToken">The token.</param>
        public Task SendAsync(HostMessage message, CancellationToken cancellationToken)
        {
            received.Enqueue(message);
            if (message is RequestRejected { Detail: "sentinel" })
            {
                finished.TrySetResult();
            }

            return Task.CompletedTask;
        }

        /// <summary>Waits until cancelled.</summary>
        /// <param name="cancellationToken">The token.</param>
        public async Task<ClientMessage?> ReceiveAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            return null;
        }

        /// <summary>Does nothing.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
