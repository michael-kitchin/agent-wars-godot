using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>What the banners are told from the Players feed.</summary>
/// <remarks>
/// <para>Purpose: Who counts as dropped, and whom the match waits for, is decided here and not on the screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Away people are named once, a stand-in's seat and this client's own seat are not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BannersFeedTests
{
    private static readonly BannerConnection Connected = new(ConnectionStateInput.Connected, 0, 10, null);

    private static PlayersFeed Feed(PlayersFeedPause pause, params PlayersFeedHuman[] humans) => new(
        [.. humans],
        [new(1, false, "N. America", null, false), new(2, false, "E. Asia", null, false), new(3, false, "Oceania", null, false), new(4, true, "Europe", "Rex", false)],
        [],
        pause,
        new PlayersFeedContext { OwnSeat = 1, Hosting = false, YouControl = false, Dedicated = false, DoorOpen = false, JoinAddress = null, Turn = 3, InBattle = false, StandIn = null, StandInUnknown = true });

    private static readonly PlayersFeedPause None = new(false, [], false, false);

    /// <summary>An away person is a dropped player, but not this client's own seat, and not a stand-in's.</summary>
    /// <remarks>
    /// <para>Purpose: The dropped notice names the right people.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the second seat is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAwayPeopleWithNoStandInAreDropped()
    {
        PlayersFeed feed = Feed(
            None,
            new PlayersFeedHuman(1, "Me", LobbyPresenceInput.Away, false, false, null),
            new PlayersFeedHuman(2, "Halyard", LobbyPresenceInput.Away, false, false, null),
            new PlayersFeedHuman(3, "Corsair", LobbyPresenceInput.Away, true, false, null));
        MatchBannersInput input = BannersFeed.Of(feed, Connected, null, null);
        Assert.Equal(["Halyard"], input.DroppedNames);
        Assert.Equal("Halyard lost connection.", Assert.Single(MatchBanners.Of(input)).Title);
    }

    /// <summary>A pause names the seats by their players, else by their sides.</summary>
    /// <remarks>
    /// <para>Purpose: Words like "Waiting for Halyard" use a person's name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A waited player is named once, in the waiting banner, and not again as dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWaitedPlayerIsNamedOnceByTheirName()
    {
        PlayersFeedPause pause = new(true, [2, 3], false, true) { Cause = PauseCauseInput.WaitingForSeats };
        PlayersFeed feed = Feed(pause, new PlayersFeedHuman(2, "Halyard", LobbyPresenceInput.Away, false, false, null), new PlayersFeedHuman(3, null, LobbyPresenceInput.Away, false, false, null));
        ImmutableArray<Banner> banners = MatchBanners.Of(BannersFeed.Of(feed, Connected, null, null));
        Banner banner = Assert.Single(banners);
        Assert.Equal("Waiting for Halyard and Oceania to rejoin.", banner.Title);
        Assert.Equal(BannerAction.StopWaiting, banner.Action);
    }

    /// <summary>A lost connection hides the rest, whatever the feed holds.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of a connection that is down are old.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the reconnecting banner shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostConnectionHidesTheFeed()
    {
        PlayersFeed feed = Feed(new PlayersFeedPause(true, [2], false, false) { Cause = PauseCauseInput.WaitingForSeats }, new PlayersFeedHuman(2, "Halyard", LobbyPresenceInput.Away, false, false, null));
        Banner banner = Assert.Single(MatchBanners.Of(BannersFeed.Of(feed, new BannerConnection(ConnectionStateInput.Reconnecting, 2, 10, null), null, null)));
        Assert.Equal(BannerKind.Connection, banner.Kind);
        Assert.Contains("attempt 2 of 10", banner.Text, StringComparison.Ordinal);
    }

    /// <summary>The clock banner shows in the last fifteen seconds, and the pill when it is calm.</summary>
    /// <remarks>
    /// <para>Purpose: The pill and the banner follow one model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No banner at a minute, the banner at fifteen seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheClockBannerAppearsInTheLastFifteenSeconds()
    {
        Assert.Empty(MatchBanners.Of(BannersFeed.Of(Feed(None), Connected, new ClockInput(ClockKindInput.Turn, 120000, 60000, true), null)));
        Banner banner = Assert.Single(MatchBanners.Of(BannersFeed.Of(Feed(None), Connected, new ClockInput(ClockKindInput.Turn, 120000, 15000, true), null)));
        Assert.Equal("15 seconds left.", banner.Title);
    }

    /// <summary>The seats the host flags become the banner's names, with the viewer's control.</summary>
    /// <remarks>
    /// <para>Purpose: The client never judges which seats wait. It names the flagged ones by their side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The flagged seats in seat order by side name, the control flag copied, and nothing without a flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlaggedSeatsBecomeTheLoadedSeatWait()
    {
        PlayersFeed flagged = Feed(
            None,
            new PlayersFeedHuman(1, "Me", LobbyPresenceInput.Connected, false, false, null),
            new PlayersFeedHuman(3, null, LobbyPresenceInput.Open, false, false, null) { CanHandToAi = true },
            new PlayersFeedHuman(2, "Halyard", LobbyPresenceInput.Away, false, false, null) { CanHandToAi = true });

        BannerSeatWait wait = BannersFeed.Of(flagged with { Context = flagged.Context with { YouControl = true } }, Connected, null, null).SeatWait!;

        Assert.Equal(["E. Asia", "Oceania"], wait.Names);
        Assert.True(wait.YouControl);
        Assert.False(BannersFeed.Of(flagged, Connected, null, null).SeatWait!.YouControl);
        Assert.Null(BannersFeed.Of(Feed(None, new PlayersFeedHuman(2, "Halyard", LobbyPresenceInput.Away, false, false, null)), Connected, null, null).SeatWait);
    }
}
