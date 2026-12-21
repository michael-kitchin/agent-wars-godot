using AgentWars.Core.Seats;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests that the host player can steer the commanders of a hosted match.</summary>
/// <remarks>
/// <para>Purpose: The user decided that the commander controls belong to the host only. The client's controls for the host player call <see cref="HostedRun.Commanders"/>, so a change made through them must reach the match that the lobby started, and every seat must read the result.</para>
/// <para>When to use: Run them after a change to the hosted run, its commander controls or the way a lobby starts a match.</para>
/// <para>Expected outcome: A nickname that the host player gave an AI seat shows in the next status of every seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedCommanderControlsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A change of nickname through the run's controls reaches the guests, and no side has a model.</summary>
    [Fact]
    public async Task TheHostPlayerRenamesAnAiSeatOfAHostedMatch()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA", plan: rig.Plan(turns: 3)));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await guest.WaitForAsync<MatchStarting>(_ => true);

        Assert.False(run.Commanders.AnySideHasModel);
        Task<SeatViewUpdate> waiting = guest.WaitForAsync<SeatViewUpdate>(update => update.View.Seats.Any(seat => seat.Id.Number == 3 && seat.Nickname == "Ace"));
        run.Commanders.Describe(new SeatId(3), null, "Ace");

        SeatViewUpdate named = await waiting;
        Assert.Equal(SeatKind.Ai, named.View.Seats.Single(seat => seat.Id.Number == 3).Kind);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }
}
