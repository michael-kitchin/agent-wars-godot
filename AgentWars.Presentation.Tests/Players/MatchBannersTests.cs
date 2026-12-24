using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the banners at the top of the map.</summary>
/// <remarks>
/// <para>Purpose: Checks the banners at the top of the map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchBannersTests
{
    /// <summary>A quiet match has no banner.</summary>
    /// <remarks>
    /// <para>Purpose: A quiet match has no banner.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingToSayGivesNoBanner()
    {
        Assert.Empty(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, null)));
    }

    /// <summary>Reconnecting shows the attempt and Leave match, and only that.</summary>
    /// <remarks>
    /// <para>Purpose: Reconnecting shows the attempt and Leave match, and only that.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostConnectionHidesTheOtherBannersAndOffersLeave()
    {
        var banners = MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Reconnecting, 3, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, ["Halyard"], null, null));
        Banner banner = Assert.Single(banners);
        Assert.Equal(BannerKind.Connection, banner.Kind);
        Assert.Equal("Connection to the host lost.", banner.Title);
        Assert.Equal("Reconnecting, attempt 3 of 10. Your Ready orders are kept on the host.", banner.Text);
        Assert.Equal(BannerAction.LeaveMatch, banner.Action);
        Assert.Equal("Leave match", banner.ActionLabel);
        Assert.False(banner.FiledInReports);
    }

    /// <summary>An ended connection shows the reason the connection gave.</summary>
    /// <remarks>
    /// <para>Purpose: An ended connection shows the reason the connection gave.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGoodbyeShowsItsReasonWithLeave()
    {
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Ended, 0, 10, ConnectionEndCause.HostLeft), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, null)));
        Assert.Equal(BannerKind.Ended, banner.Kind);
        Assert.Equal("The host left the game.", banner.Title);
        Assert.Equal("Leave match", banner.ActionLabel);
        Assert.Equal(BannerAction.LeaveMatch, banner.Action);
    }

    /// <summary>A dropped player is named, with standing orders, and filed in Reports.</summary>
    /// <remarks>
    /// <para>Purpose: A dropped player is named, with standing orders, and filed in Reports.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlayerWhoDroppedGetsTheDisconnectNoticeAndOnlyThatOneIsFiled()
    {
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, ["Halyard"], null, null)));
        Assert.Equal("Halyard lost connection.", banner.Title);
        Assert.Equal("Their side plays its standing orders until they rejoin.", banner.Text);
        Assert.True(banner.FiledInReports);
        Banner two = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, ["Halyard", "Corsair"], null, null)));
        Assert.Equal("Halyard and Corsair lost connection.", two.Title);
    }

    /// <summary>Control sees the waiting banner with Stop waiting.</summary>
    /// <remarks>
    /// <para>Purpose: Control sees the waiting banner with Stop waiting.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePlayerInControlCanStopWaiting()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard"], QuestionOpen = false, CanAnswer = true, ResumedAfterEmpty = false };
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, [], null, null)));
        Assert.Equal(BannerKind.WaitingForPlayer, banner.Kind);
        Assert.Equal("Waiting for Halyard to rejoin.", banner.Title);
        Assert.Equal("The turn resolves when they are back or you stop waiting.", banner.Text);
        Assert.Equal(BannerAction.StopWaiting, banner.Action);
        Assert.Equal("Stop waiting", banner.ActionLabel);
    }

    /// <summary>Another player is told that the host decides, with no button.</summary>
    /// <remarks>
    /// <para>Purpose: Another player is told that the host decides, with no button.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpenQuestionAsksThePlayerInControlToAnswerAndIsNotCalledWaiting()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard"], QuestionOpen = true, CanAnswer = true, ResumedAfterEmpty = false };
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, ["Halyard"], null, null)));
        Assert.Equal(BannerKind.AnswerNeeded, banner.Kind);
        Assert.Equal("Halyard dropped out.", banner.Title);
        Assert.Equal(BannerAction.Answer, banner.Action);
        Assert.Equal("Answer\u2026", banner.ActionLabel);
    }

    [Fact]
    public void PlayersWithoutControlReadThatTheHostIsDeciding()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard"], QuestionOpen = true, CanAnswer = false, ResumedAfterEmpty = false };
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, ["Halyard"], null, null)));
        Assert.Equal(BannerKind.HostDeciding, banner.Kind);
        Assert.Equal("Halyard dropped out.", banner.Title);
        Assert.Equal("The host is deciding.", banner.Text);
        Assert.Equal(BannerAction.None, banner.Action);
        Assert.Equal("Halyard dropped out. The host is deciding.", DropDialogModel.OthersSee("Halyard"));
    }

    /// <summary>After the host chose to wait the banner says who decided.</summary>
    /// <remarks>
    /// <para>Purpose: After the host chose to wait the banner says who decided.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhenTheHostChoseToWaitOthersAreToldSo()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard", "Corsair"], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false };
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, [], null, null)));
        Assert.Equal("Waiting for Halyard and Corsair to rejoin.", banner.Title);
        Assert.Contains("The host chose to wait", banner.Text, StringComparison.Ordinal);
        Assert.Equal(BannerAction.None, banner.Action);
    }

    /// <summary>The first player back after nobody was connected reads that it was paused.</summary>
    /// <remarks>
    /// <para>Purpose: The first player back after nobody was connected reads that it was paused.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePlayerWhoReturnsFirstAfterAnEmptyPauseIsToldItWasPaused()
    {
        var pause = new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = true };
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, [], null, null)));
        Assert.Equal(BannerKind.PausedAfterEmpty, banner.Kind);
        Assert.Contains("paused", banner.Title, StringComparison.Ordinal);
    }

    /// <summary>A clock under 15 seconds has a banner, and a stopped one does not.</summary>
    /// <remarks>
    /// <para>Purpose: A clock under 15 seconds has a banner, and a stopped one does not.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheClockBannerAppearsOnlyInTheLastFifteenSecondsWhileItRuns()
    {
        Assert.Empty(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], new ClockInput(ClockKindInput.Turn, 60_000, 15_001, true), null)));
        Assert.Empty(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], new ClockInput(ClockKindInput.Turn, 60_000, 5_000, false), null)));
        Banner turn = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], new ClockInput(ClockKindInput.Turn, 60_000, 15_000, true), null)));
        Assert.Equal("15 seconds left.", turn.Title);
        Assert.Contains("not marked Ready", turn.Text, StringComparison.Ordinal);
        Assert.Equal("1 second left.", Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], new ClockInput(ClockKindInput.Beat, 30_000, 900, true), null))).Title);
        Assert.Contains("Ignore", Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], new ClockInput(ClockKindInput.Offer, 30_000, 9_000, true), null))).Text, StringComparison.Ordinal);
    }

    /// <summary>The battle banner has Watch only for a seat that sees the hex.</summary>
    /// <remarks>
    /// <para>Purpose: The battle banner has Watch only for a seat that sees the hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleBannerNamesTheSidesAndTheContinentAndNeverTheHex()
    {
        var seen = new BannerBattleInput(["Corsair", "E. Asia"], "Europe", 14, true);
        Banner watch = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, seen)));
        Assert.Equal("Corsair and E. Asia are fighting a battle in Europe.", watch.Title);
        Assert.Equal("Turn 14 finishes resolving when the battle ends.", watch.Text);
        Assert.Equal(BannerAction.Watch, watch.Action);
        Assert.Equal("Watch", watch.ActionLabel);
        Banner hidden = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, seen with { CanWatch = false })));
        Assert.Equal(BannerAction.None, hidden.Action);
        Assert.Null(hidden.ActionLabel);
        Assert.DoesNotContain(typeof(BannerBattleInput).GetProperties(), property => property.Name.Contains("Hex", StringComparison.Ordinal));
    }

    /// <summary>Pause, dropped, clock and battle come in that order.</summary>
    /// <remarks>
    /// <para>Purpose: Pause, dropped, clock and battle come in that order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBannersComeInOrder()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard"], QuestionOpen = false, CanAnswer = true, ResumedAfterEmpty = false };
        var banners = MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, ["Corsair"], new ClockInput(ClockKindInput.Turn, 60_000, 10_000, true), new BannerBattleInput(["A"], null, 3, true)));
        Assert.Equal([BannerKind.WaitingForPlayer, BannerKind.PlayerDropped, BannerKind.ClockLow, BannerKind.Battle], banners.Select(banner => banner.Kind));
        Assert.Equal("A is fighting a battle.", banners[3].Title);
    }

    /// <summary>No banner but the dropped player is filed.</summary>
    /// <remarks>
    /// <para>Purpose: No banner but the dropped player is filed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheDisconnectNoticeIsFiledInReports()
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard"], QuestionOpen = false, CanAnswer = true, ResumedAfterEmpty = false };
        var banners = MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, ["Corsair"], new ClockInput(ClockKindInput.Turn, 60_000, 10_000, true), new BannerBattleInput(["A"], null, 3, true)));
        Assert.Equal([BannerKind.PlayerDropped], banners.Where(banner => banner.FiledInReports).Select(banner => banner.Kind));
    }

    /// <summary>Builds a quiet input that waits for loaded seats.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to what it is about.</para>
    /// <para>When to use: By the tests of the loaded-seat banner.</para>
    /// <para>Expected outcome: An input with no pause and the given waiting seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchBannersInput Waiting(BannerSeatWait? wait, ConnectionStateInput state = ConnectionStateInput.Connected, ClockInput? clock = null, ImmutableArray<string>? dropped = null) =>
        new(new BannerConnection(state, 1, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, dropped ?? [], clock, null) { SeatWait = wait };

    /// <summary>The person in control is told what the match waits for and gets a button to the Players tab.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match that waits for open seats is never silent.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An amber banner with the control sentence and the Players button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedMatchThatWaitsTellsControlWhereToGiveSeatsToTheAi()
    {
        Banner banner = Assert.Single(MatchBanners.Of(Waiting(new BannerSeatWait(["Oceania", "seat 4"], true))));

        Assert.Equal(BannerKind.WaitingForLoadedSeats, banner.Kind);
        Assert.Equal("Waiting for Oceania and seat 4 to take their seats.", banner.Title);
        Assert.Equal("The match was loaded and waits for every human seat. Give a seat to an AI commander from the Players tab, or wait for its player.", banner.Text);
        Assert.Equal(BannerAction.ShowPlayers, banner.Action);
        Assert.Equal("Players", banner.ActionLabel);
        Assert.Equal(BannerTone.Warning, banner.Tone);
    }

    /// <summary>Everyone else is told that the host can give a seat to the AI, and has no button.</summary>
    /// <remarks>
    /// <para>Purpose: A guest cannot hand a seat over, so the banner says who can.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The other sentence, no action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGuestSeesWhoCanGiveTheSeat()
    {
        Banner banner = Assert.Single(MatchBanners.Of(Waiting(new BannerSeatWait(["Oceania"], false))));

        Assert.Equal("The match was loaded and waits for every human seat. The host can give a seat to an AI commander.", banner.Text);
        Assert.Equal(BannerAction.None, banner.Action);
        Assert.Null(banner.ActionLabel);
    }

    /// <summary>No banner without a waiting seat, and none under a lost connection.</summary>
    /// <remarks>
    /// <para>Purpose: Like every other banner, it hides under "Connection to the host lost".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No banner for null or empty names, and only the connection banner while reconnecting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBannerIsAbsentWithNothingToWaitForAndHiddenUnderALostConnection()
    {
        Assert.Empty(MatchBanners.Of(Waiting(null)));
        Assert.Empty(MatchBanners.Of(Waiting(new BannerSeatWait([], true))));
        Assert.Equal(BannerKind.Connection, Assert.Single(MatchBanners.Of(Waiting(new BannerSeatWait(["Oceania"], true), ConnectionStateInput.Reconnecting))).Kind);
    }

    /// <summary>The banner sits after the dropped notice and before the clock.</summary>
    /// <remarks>
    /// <para>Purpose: It follows the other waiting banners and comes before the clock banner.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Dropped, loaded seats, then the clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBannerSitsAfterTheWaitingBannersAndBeforeTheClock()
    {
        var clock = new ClockInput(ClockKindInput.Turn, 60000, 5000, true);

        var banners = MatchBanners.Of(Waiting(new BannerSeatWait(["Oceania"], true), clock: clock, dropped: ["Halyard"]));

        Assert.Equal([BannerKind.PlayerDropped, BannerKind.WaitingForLoadedSeats, BannerKind.ClockLow], banners.Select(banner => banner.Kind));
    }
}
