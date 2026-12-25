using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AgentWars.Core.Battles;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that a model-led side writes to the human it fights in a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's AI party had no one to write to in a battle against a human, and the port's writes to the human as it does on the world map, a corrected rule.</para>
/// <para>When to use: Runs with the host tests. No real model is called.</para>
/// <para>Expected outcome: The battle's talk prompt names the human as the side to write to, and the human's connection receives the line marked as written in the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the case plays on.</param>
public sealed class HumanBattleTalkTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const string Orders = """{"strategy":"Hold the line.","propaganda":"","orders":[]}""";

    private const string Words = "Lay down your arms.";

    private static readonly BattleSettings Every = new(AiOnlyBattles.None, null, HumanBattles.Every);

    /// <summary>The AI party's battle message reaches the human it fights.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the whole path: the host offers the human as a recipient, the talk is stored, and the human's client is sent the line.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A battle talk is asked, and the human receives the message from seat 2, marked as written in the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAiPartyWritesToTheHumanItFights()
    {
        ConcurrentQueue<string> battleTalks = [];
        var calls = new FakeModelCalls((_, request, _) =>
        {
            string last = request.Messages[^1]["content"]!.GetValue<string>();
            bool talk = last.Contains("# Diplomacy: turn", StringComparison.Ordinal);
            if (talk && last.Contains("battle beat", StringComparison.Ordinal))
            {
                // The battle prompt names the one side that may be written to.
                string to = Regex.Match(last, @"code (?<code>[^,\s]+),").Groups["code"].Value;
                battleTalks.Enqueue(to);
                return Task.FromResult(FakeModelCalls.Text($$"""{"messages":[{"to":"{{to}}","text":"{{Words}}"}],"stances":[]}"""));
            }

            return Task.FromResult(FakeModelCalls.Text(talk ? """{"messages":[],"stances":[]}""" : Orders));
        });
        var setup = new ModelSessionSetup
        {
            Messages = true,
            TurnLimit = 2,
            WaitsForObserver = false,
            LedSeats = new HashSet<int> { 2 },
            Prepare = opening => BattleScenes.Contested(maps.Map, opening, Every, 1, 2),
        };
        await using var harness = new ModelSessionHarness(maps.Map, "HA", calls, setup);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.SendAsync(new StartBattleRequest(BattleScenes.Hex(maps.Map)));

        // The harness's wait gives up after minutes, so a host that never sends the line fails the case and does not hang it.
        await harness.WaitUntilAsync(() => client.Received.Any(message => message is MessagesUpdate update && update.Messages.Any(line => line.Text == Words)));

        MessageLine received = client.Received.OfType<MessagesUpdate>().SelectMany(update => update.Messages).First(line => line.Text == Words);
        Assert.Equal(new SeatId(2), received.From);
        Assert.Equal(new SeatId(1), received.To);
        Assert.True(received.InBattle);
        Assert.NotEmpty(battleTalks);
        Assert.All(battleTalks, code => Assert.NotEmpty(code));
    }
}
