using System.Text.Json;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that the birth records reach human clients and observers and never an AI side.</summary>
/// <remarks>
/// <para>Purpose: Electron shows the same Bonuses tooltip for every unit, so the host sends the birth facts of the units a human sees.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Each update that holds a view also holds the records. The view itself holds none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitBirthMessageTests(MapFixture maps) : IClassFixture<MapFixture>
{

    /// <summary>The view update of a human seat has a record for each unit in the view.</summary>
    /// <remarks>
    /// <para>Purpose: The client builds its tooltips from them.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Equal counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatViewCarriesTheRecordsOfItsUnits()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2);
        TestClient human = await harness.ConnectSeatedClientAsync(1);

        SeatViewUpdate update = await human.WaitForAsync<SeatViewUpdate>(_ => true);

        Assert.Equal(update.View.Own.Units.Length + update.View.OtherUnits.Length, update.Births.Length);
        Assert.NotEmpty(update.Births);
        Assert.All(update.View.Own.Units.Where(unit => unit.Id.Type != AgentWars.Core.Units.UnitType.Missile), unit => Assert.NotNull(unit.Service));
        var theirs = update.View.OtherUnits.Select(unit => unit.Id).ToHashSet();
        Assert.All(update.Births.Where(birth => theirs.Contains(birth.Unit)), birth => Assert.Null(birth.Service));

        var read = Assert.IsType<SeatViewUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));
        Assert.Equal(update.Births.Select(birth => birth.Service), read.Births.Select(birth => birth.Service));
        Assert.Equal(update.View.Own.Units.Select(unit => unit.Service), read.View.Own.Units.Select(unit => unit.Service));
    }

    /// <summary>An observer of all sides gets a record for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: It sees every unit.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Equal counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverOfEverySideGetsEveryUnitsRecord()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(null));

        ObserverViewUpdate update = await client.WaitForAsync<ObserverViewUpdate>(_ => true);

        Assert.Equal(update.View.OtherUnits.Length, update.Births.Length);
    }

    /// <summary>Viewing as one seat gives the records of that seat view only.</summary>
    /// <remarks>
    /// <para>Purpose: No other seat unit out of its sight may appear.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every record names a unit of the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverWhoViewsAsASeatGetsOnlyThatSeatsRecords()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true);
        TestClient client = await harness.ConnectClientAsync();
        await client.SendAsync(new ObserveRequest(new SeatId(2)));

        ObserverViewUpdate update = await client.WaitForAsync<ObserverViewUpdate>(_ => true);
        Assert.All(update.Births.Where(birth => birth.Unit.Type != AgentWars.Core.Units.UnitType.Missile), birth => Assert.NotNull(birth.Service));

        HashSet<AgentWars.Core.Units.UnitId> inView = [.. update.View.Own.Units.Select(unit => unit.Id), .. update.View.OtherUnits.Select(unit => unit.Id)];
        Assert.All(update.Births, birth => Assert.Contains(birth.Unit, inView));
    }

    /// <summary>The end message holds the records of the final view.</summary>
    /// <remarks>
    /// <para>Purpose: The last turn summary needs them too.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Records for the final view units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheEndOfTheMatchCarriesTheRecords()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 1);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        await human.WaitForAsync<SeatViewUpdate>(_ => true);
        await human.SendAsync(new ReadyRequest(1, OrderSet.Empty));

        MatchEnded ended = await human.WaitForAsync<MatchEnded>(_ => true);

        Assert.NotEmpty(ended.Births);
    }

    /// <summary>The view that a scripted commander gets has no member for births.</summary>
    /// <remarks>
    /// <para>Purpose: No briefing or tool result of an AI side may change.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The JSON has no Births member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheViewAsJsonHoldsNoBirths()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 1);
        TestClient human = await harness.ConnectSeatedClientAsync(1);
        SeatViewUpdate update = await human.WaitForAsync<SeatViewUpdate>(_ => true);

        string json = JsonSerializer.Serialize(update.View, ViewJson.Options);

        Assert.DoesNotContain("Births", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ForHire", json, StringComparison.OrdinalIgnoreCase);
    }
}
