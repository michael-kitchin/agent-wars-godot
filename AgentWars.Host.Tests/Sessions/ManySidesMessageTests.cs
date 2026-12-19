using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Plays six sides for six turns with messages, over both transports.</summary>
/// <remarks>
/// <para>Purpose: Two humans, two model-led seats and two scripted seats, one of which is knocked out. A human drops and returns, the host seat changes the options, and one model-led seat always fails its talk. What each client collected must be what the table of who reads what gives for the final state.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ManySidesMessageTests
{
    /// <summary>The orders reply of every model seat.</summary>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>Tells whether a request is the call for a talk and not for orders.</summary>
    /// <remarks>
    /// <para>Purpose: A fake service must tell the two calls apart.</para>
    /// <para>When to use: In the script of the fake service.</para>
    /// <para>Expected outcome: True for the talk call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static bool IsTalk(ChatRequest request) => request.Messages[^1]["content"]!.GetValue<string>().Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <summary>Tells which AI seat a request is for.</summary>
    /// <remarks>
    /// <para>Purpose: A fake service answers each seat by itself.</para>
    /// <para>When to use: In the script of the fake service.</para>
    /// <para>Expected outcome: The seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, for the home names.</param>
    /// <param name="request">The request.</param>
    private static int SeatOf(MatchState state, ChatRequest request) =>
        state.Seats.First(seat => seat.Kind == SeatKind.Ai && request.Messages[0]["content"]!.GetValue<string>().Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal)).Id.Number;

    /// <summary>Rebuilds the history that a client holds from the updates it was sent.</summary>
    /// <remarks>
    /// <para>Purpose: A screen replaces its history on a restart and adds to it otherwise, and so does this.</para>
    /// <para>When to use: After the match has ended.</para>
    /// <para>Expected outcome: The lines in the order they arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static ImmutableArray<MessageLine> HistoryOf(TestClient client)
    {
        List<MessageLine> lines = [];
        foreach (MessagesUpdate update in client.Received.OfType<MessagesUpdate>())
        {
            if (update.IsRestart)
            {
                lines.Clear();
            }

            lines.AddRange(update.Messages);
        }

        return [.. lines];
    }

    /// <summary>Reads what the table gives a seat after the match.</summary>
    /// <remarks>
    /// <para>Purpose: The expected history of a client.</para>
    /// <para>When to use: After the match has ended.</para>
    /// <para>Expected outcome: The lines that the row for everyone gives the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The final state.</param>
    /// <param name="seat">The seat the client holds.</param>
    private static ImmutableArray<MessageLine> Expected(MatchState state, int seat) =>
        [.. MessageVisibility.VisibleTo(state, MessageReader.Everyone, new SeatId(seat)).Select(message => new MessageLine(message.From, message.To, message.Text, message.TurnNumber))];

    /// <summary>The match of six sides.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the whole path of messages with several humans, models and transports.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both clients end with exactly the history that the table gives their seat, the failing model never writes, the working one does, the options change reached the file, and the knocked-out seat is in no line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="socket">Whether the clients connect over a socket.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SixSidesPlaySixTurnsAndEveryClientHoldsWhatTheTableGivesIt(bool socket)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        MatchState? known = null;
        var calls = new FakeModelCalls((_, request, _) =>
        {
            if (!IsTalk(request))
            {
                return Task.FromResult(FakeModelCalls.Text(Orders));
            }

            return SeatOf(known!, request) switch
            {
                3 => Task.FromResult(FakeModelCalls.Text($$"""{"messages":[{"to":"{{known!.Seats[0].Code}}","text":"From the model of three."},{"to":"{{known.Seats[3].Code}}","text":"Three to four."}],"stances":[]}""")),
                _ => throw new HttpRequestException("This seat never answers a talk."),
            };
        });
        var setup = new ModelSessionSetup
        {
            TurnLimit = 6,
            Messages = true,
            HostSeat = 1,
            Topology = socket ? new SocketTopology() : null,
            LedSeats = new HashSet<int> { 3, 4 },
            Prepare = state => known = KnockoutConsequences.Apply(state.WithSeat(new SeatId(6), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(6)),
        };
        await using var harness = new ModelSessionHarness(map, "HHAAAA", calls, setup);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        TestClient lastSecond = second;

        for (int turn = 1; turn <= 6; turn++)
        {
            await host.WaitForViewAsync(update => update.View.TurnNumber == turn);
            if (turn == 4)
            {
                // The player who dropped is a different player from the one who takes the seat, so the host opens it first. Without a sign-in this finds no player and changes nothing.
                await host.SendAsync(new ReleaseSeatRequest(new SeatId(2)));
                lastSecond = await harness.ConnectSeatedClientAsync(2);
            }

            await lastSecond.WaitForViewAsync(update => update.View.TurnNumber == turn);
            await host.SendAsync(new StageMessageRequest(turn, null, $"Public of one on turn {turn}."));
            await host.SendAsync(new StageMessageRequest(turn, new SeatId(3), $"One to three on turn {turn}."));
            await lastSecond.SendAsync(new StageMessageRequest(turn, new SeatId(1), $"Two to one on turn {turn}."));
            if (turn == 3)
            {
                await host.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
            }

            if (turn == 5)
            {
                await host.SendAsync(new ChangeOptionsRequest(true, AgreementOptions.Default));
            }

            await host.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
            if (turn == 3)
            {
                // The second player drops without sending Ready, and the turn does not wait for a vacant seat.
                await lastSecond.DisposeAsync();
            }
            else
            {
                await lastSecond.SendAsync(new ReadyRequest(turn, OrderSet.Empty));
            }
        }

        await host.WaitForAsync<MatchEnded>(_ => true);
        await lastSecond.WaitForAsync<MatchEnded>(_ => true);
        MatchState final = await harness.Running;

        Assert.Equal(Expected(final, 1), HistoryOf(host));
        Assert.Equal(Expected(final, 2), HistoryOf(lastSecond));
        Assert.Contains(final.Diplomacy.Messages, message => message.From.Number == 3 && message.Text == "From the model of three.");
        Assert.DoesNotContain(final.Diplomacy.Messages, message => message.From.Number is 4 or 5 or 6);
        Assert.DoesNotContain(final.Diplomacy.Messages, message => message.To?.Number == 6);
        Assert.Contains(harness.Store.States, state => !state.Settings.Diplomacy.AiMessages);
        Assert.True(final.Settings.Diplomacy.AiMessages);
        Assert.IsType<MatchEnded>(host.Received.Last(message => message is not Goodbye));
        Assert.IsType<MatchEnded>(lastSecond.Received.Last(message => message is not Goodbye));
    }
}
