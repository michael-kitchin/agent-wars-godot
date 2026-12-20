using AgentWars.Core.Diplomacy;
using AgentWars.Core.State;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests that the two message options travel through the lobby and into the match.</summary>
/// <remarks>
/// <para>Purpose: A guest must read, before the start, whether knocked-out players may write and whether direct messages are revealed, and the match must then run with the values the lobby showed.</para>
/// <para>When to use: Run them after a change to the lobby's options or to the building of a match.</para>
/// <para>Expected outcome: The lobby reads a loaded match's values, and a started match's view carries the values of the lobby.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyMessageOptionsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The lobby reads both options from the settings of a match.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match's lobby shows what the file says.</para>
    /// <para>When to use: Run it with the host tests.</para>
    /// <para>Expected outcome: Both values are kept, and the options are offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLobbyReadsBothOptionsFromTheMatchSettings()
    {
        MatchSettings settings = MatchOpening.DefaultSettings with { Diplomacy = DiplomacySettings.Default with { KnockedOutMayMessage = true, RevealDirectMessages = true } };

        LobbySettings read = LobbyContents.SettingsOf(settings);

        Assert.True(read.KnockedOutMayMessage);
        Assert.True(read.RevealDirectMessages);
        Assert.True(read.IsOffered());
        Assert.False(LobbyContents.SettingsOf(MatchOpening.DefaultSettings).RevealDirectMessages);
    }

    /// <summary>A started match carries the options the lobby showed.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's choice must reach the rules, or the lobby would promise what the match does not do.</para>
    /// <para>When to use: Run it after a change to the match builder.</para>
    /// <para>Expected outcome: The guest's first view holds both options as on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStartedMatchRunsWithTheLobbysMessageOptions()
    {
        await using var rig = new HostedGameRig(maps.Map);
        HostedLobby lobby = rig.Lobby("HHA");
        rig.Game.BeginLobby(lobby with { Content = lobby.Content with { Settings = lobby.Content.Settings with { KnockedOutMayMessage = true, RevealDirectMessages = true } } });
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        SeatViewUpdate view = await guest.WaitForViewAsync(_ => true);
        Assert.True(view.View.Settings.Diplomacy.KnockedOutMayMessage);
        Assert.True(view.View.Settings.Diplomacy.RevealDirectMessages);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }
}
