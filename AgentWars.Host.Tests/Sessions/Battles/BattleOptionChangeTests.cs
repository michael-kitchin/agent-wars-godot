using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that the host seat changes the battle options during a match.</summary>
/// <remarks>
/// <para>Purpose: Proves that only the host seat may change them, that a bad value is refused, and that an option a request does not name stays as it was.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleOptionChangeTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static ChangeOptionsRequest Change(AiOnlyBattles? mode = null, string? limit = null, HumanBattles? humans = null) =>
        new(true, AgreementOptions.Default, mode, limit, humans);

    /// <summary>The host seat changes each battle option and leaves the others.</summary>
    /// <remarks>
    /// <para>Purpose: A request that names one option changes only it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The state holds the new settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheHostSeatChangesTheBattleOptions()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(mode: AiOnlyBattles.Unbalanced));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.AiOnly == AiOnlyBattles.Unbalanced);
        await host.SendAsync(Change(limit: "unlimited"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.BeatLimit is null);
        await host.SendAsync(Change(humans: HumanBattles.Every));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.WithHumans == HumanBattles.Every);

        Assert.Equal(new BattleSettings(AiOnlyBattles.Unbalanced, null, HumanBattles.Every), harness.Match.State.Settings.Battles);
    }

    /// <summary>Another seat and a bad beat limit are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat changes the options, and only to values the options take.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Not the host seat, and invalid options, with the settings unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnotherSeatAndABadLimitAreRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);

        await other.SendAsync(Change(mode: AiOnlyBattles.Random));
        RequestRejected fromOther = await other.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(Change(limit: "25"));
        RequestRejected badLimit = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NotHostSeat, fromOther.Reason);
        Assert.Equal(RejectionReason.InvalidOptions, badLimit.Reason);
        Assert.Equal(BattleSettings.Off, harness.Match.State.Settings.Battles);
    }
}
