using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Host.Tests.Keys;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that the AI sides' stored plans reach no client and no log line, and neither does the key of whom a load asks.</summary>
/// <remarks>
/// <para>Purpose: The key holds every plan of the turn, so a client or a log that held it would show the sides' moves before the turn resolves.</para>
/// <para>When to use: Runs with the host tests, alone, because it sets the log's sink.</para>
/// <para>Expected outcome: No message and no line names the key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
[Collection("SharedLogger")]
public sealed class TurnPlansPrivacyTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>Collects every log line.</summary>
    /// <remarks>
    /// <para>Purpose: The lines are read after the match.</para>
    /// <para>When to use: Set for the test.</para>
    /// <para>Expected outcome: Every line at any level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly KeyLogSink _sink = Capture();

    /// <summary>Starts to collect the log.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the sink before the match starts.</para>
    /// <para>When to use: By the field initializer.</para>
    /// <para>Expected outcome: A sink at trace level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static KeyLogSink Capture()
    {
        var sink = new KeyLogSink();
        GameLog.Configure(LogLevel.Trace, sink);
        return sink;
    }

    /// <summary>Puts the log back.</summary>
    /// <remarks>
    /// <para>Purpose: Other tests run with the usual level.</para>
    /// <para>When to use: After each test.</para>
    /// <para>Expected outcome: Info level and no sink.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>A match that opens with a battle sends no message and writes no line that names the plans.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the key from the wire and the log.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A file state holds the key, and neither the seated client's messages nor the log lines name it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ThePlansReachNoClientAndNoLog()
    {
        var calls = new OpeningCalls();
        await using ModelSessionHarness harness = OpeningScene.Start(maps, "HAA", calls, OpeningScene.Setup(maps, calls, template: new ModelSessionSetup { LedSeats = new HashSet<int> { 2, 3 } }));
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForAsync<BattleUpdate>(update => update.View is not null);
        await client.SendAsync(new BeatReadyRequest(1, AgentWars.Core.Battles.Beats.BeatOrders.None));
        await OpeningScene.UntilAsync(harness, calls, "the plans to be stored", () => harness.Store.States.Any(state => state.TurnPlans is { Seats.Length: 2 }));
        await client.SendAsync(new ExitBattleRequest());
        await OpeningScene.UntilAsync(harness, calls, "the battle to end", () => harness.Match.State.Battle is null);

        string wire = string.Concat(client.Received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message))));
        string log = string.Join('\n', _sink.Lines);

        Assert.NotEmpty(client.Received);
        Assert.DoesNotContain("turnplans", wire, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("turn_plans", wire, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("turnplans", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("turn_plans", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("engineAttacks", wire, StringComparison.Ordinal);
        Assert.DoesNotContain("consultbasis", wire, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("consult_basis", wire, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("consultbasis", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("consult_basis", log, StringComparison.OrdinalIgnoreCase);
    }
}
