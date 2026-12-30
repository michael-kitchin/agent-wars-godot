using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Hosting;
using AgentWars.Host.Runner;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Lobby;

/// <summary>Tests the game options that the lobby carries besides the options for several humans.</summary>
/// <remarks>
/// <para>Purpose: The host player edits the game size, month, victory rule, fog of war, bonuses and agreements in the lobby, so a hostile request must be checked, every guest must read the result, and the match must be built from it.</para>
/// <para>When to use: Run them after a change to <see cref="LobbyGameSetup"/>, the options request or the match builder.</para>
/// <para>Expected outcome: Only offered values are kept, and the started match has the chosen options.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyGameSetupTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The setup of the default settings, with one change.</summary>
    private static LobbyGameSetup Changed(Func<LobbyGameSetup, LobbyGameSetup> change) => change(LobbyGameSetup.Of(MatchOpening.DefaultSettings));

    /// <summary>A setup read from settings and applied back gives the same settings.</summary>
    [Fact]
    public void ASetupRoundTripsThroughTheSettings()
    {
        LobbyGameSetup setup = Changed(current => current with { Size = GameSize.Large, StepLosses = true, StartMonth = 9, Rule = VictoryRule.MostCityHexesAtTurnLimit, TurnLimit = 30, FogOfWar = false, AiMessages = false, Agreements = AgreementOptions.All(AgreementAllowance.Off) });

        MatchSettings applied = setup.Apply(MatchOpening.DefaultSettings);

        Assert.Equal(setup with { SightCues = false }, LobbyGameSetup.Of(applied));
        Assert.Equal(MatchOpening.DefaultSettings, LobbyGameSetup.Of(MatchOpening.DefaultSettings).Apply(MatchOpening.DefaultSettings));
    }

    /// <summary>Every value that the match does not offer is refused.</summary>
    [Fact]
    public void ValuesThatAreNotOfferedAreRefused()
    {
        Assert.True(Changed(setup => setup).IsOffered());
        Assert.False(Changed(setup => setup with { StartMonth = 0 }).IsOffered());
        Assert.False(Changed(setup => setup with { StartMonth = 13 }).IsOffered());
        Assert.False(Changed(setup => setup with { Size = (GameSize)99 }).IsOffered());
        Assert.False(Changed(setup => setup with { Rule = (VictoryRule)99 }).IsOffered());
        Assert.False(Changed(setup => setup with { TurnLimit = 7 }).IsOffered());
        Assert.False(Changed(setup => setup with { Bonuses = setup.Bonuses with { Tech = (BonusLevel)99 } }).IsOffered());
        Assert.False(Changed(setup => setup with { Agreements = setup.Agreements with { JointAction = (AgreementAllowance)99 } }).IsOffered());
        Assert.False(Changed(setup => setup with { Bonuses = null! }).IsOffered());
        Assert.False(Changed(setup => setup with { Agreements = null! }).IsOffered());
    }

    /// <summary>The host player's change shows to everyone, and a bad one changes nothing.</summary>
    [Fact]
    public async Task TheHostPlayerChangesTheGameOptionsAndAGuestReadsThem()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");
        LobbyStateUpdate current = await host.WaitForAsync<LobbyStateUpdate>(_ => true);
        LobbyGameSetup setup = Changed(value => value with { StartMonth = 9, FogOfWar = false });

        await host.SendAsync(new LobbyOptionsRequest(current.Settings with { Setup = setup }));
        LobbyStateUpdate seen = await guest.WaitForAsync<LobbyStateUpdate>(state => state.Settings.Setup?.StartMonth == 9);
        await host.SendAsync(new LobbyOptionsRequest(current.Settings with { Setup = setup with { StartMonth = 13 } }));
        await guest.SendAsync(new LobbyOptionsRequest(current.Settings with { Setup = setup with { StartMonth = 2 } }));
        await lobby.BarrierAsync(host);
        await lobby.BarrierAsync(guest);

        Assert.False(seen.Settings.Setup!.FogOfWar);
        Assert.Contains(host.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.InvalidOptions);
        Assert.Contains(guest.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.NotHostSeat);
        Assert.DoesNotContain(guest.Received.OfType<LobbyStateUpdate>(), state => state.Settings.Setup?.StartMonth == 2 || state.Settings.Setup?.StartMonth == 13);
    }

    /// <summary>The started match has the options that the lobby showed.</summary>
    [Fact]
    public async Task TheStartedMatchHasTheChosenGameOptions()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var request = new NewLobbyRequest { Map = rig.Summary, Seats = [new(true), new(true)], Settings = MatchOpening.DefaultSettings, Seed = 1, LoadMap = _ => maps.Map, FindMap = id => string.Equals(id, rig.Summary.Id, StringComparison.Ordinal) ? rig.Summary : null, MatchesFolder = rig.Folder, TurnLimit = 1 };
        HostedLobbies.BeginNew(rig.Game, request);
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        LobbyStateUpdate first = await host.WaitForAsync<LobbyStateUpdate>(_ => true);
        await host.SendAsync(new LobbyOptionsRequest(first.Settings with { Setup = Changed(setup => setup with { StartMonth = 9, FogOfWar = false, Size = GameSize.Small }) }));
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        SeatViewUpdate view = await guest.WaitForAsync<SeatViewUpdate>(_ => true);

        Assert.Equal(9, view.View.Settings.Bonuses.StartMonth);
        Assert.False(view.View.Settings.FogOfWar);
        Assert.Equal(GameSize.Small, view.View.Settings.Size);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>A lobby may begin with closed seats, which a player opens later.</summary>
    [Fact]
    public async Task ALobbyCanBeginWithClosedSeats()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var request = new NewLobbyRequest { Map = rig.Summary, Seats = [new(true), new(true), new(false, Closed: true)], Settings = MatchOpening.DefaultSettings, Seed = 1, LoadMap = _ => maps.Map, FindMap = _ => rig.Summary, MatchesFolder = rig.Folder };
        HostedLobbies.BeginNew(rig.Game, request);
        TestClient host = await rig.LocalAsync();

        LobbyStateUpdate state = await host.WaitForAsync<LobbyStateUpdate>(_ => true);

        Assert.Equal(AgentWars.Host.Protocol.LobbySeatKind.Closed, state.Seats[2].Kind);
    }
}
