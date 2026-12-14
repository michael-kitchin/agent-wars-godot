using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests a crowded global match in which models lead several seats.</summary>
/// <remarks>
/// <para>Purpose: Proves that a match with six sides, one human and five model-led seats, consults each model-led seat and plays a turn with a fake model.</para>
/// <para>When to use: Runs with the host tests. No test reaches a real model.</para>
/// <para>Expected outcome: The test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ManySidesSessionTests
{
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    [Fact]
    public async Task SixSidesPlayATurnWithFiveModelsOnTheGlobalMap()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        var calls = new FakeModelCalls((_, _, _) => Task.FromResult(FakeModelCalls.Text(Orders)));
        await using var harness = new ModelSessionHarness(map, "HAAAAA", calls, turnLimit: 2);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => calls.Calls >= 5);

        await client.SendAsync(new ReadyRequest(1, AgentWars.Core.Orders.OrderSet.Empty));
        await client.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.True(calls.Calls >= 5);
        Assert.All(harness.Match.State.Seats.Where(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Ai), seat => Assert.True(seat.Memory.LastConsultationTurn >= 1));
    }
}
