using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks that a battle that waits for a player says whom it waits for.</summary>
/// <remarks>
/// <para>Purpose: The parties and the watchers of a battle must read whom a paused battle waits for.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PausedBattleBannerTests
{
    /// <summary>The waiting banner names the battle and the player while a battle is on, and keeps the match's words otherwise.</summary>
    /// <param name="inBattle">Whether a battle is on.</param>
    /// <param name="expected">The text the banner must show.</param>
    [Theory]
    [InlineData(true, "The battle is paused until Halyard (Player 2) is back.")]
    [InlineData(false, "The host chose to wait. The turn resolves when they are back or the host stops waiting.")]
    public void TheWaitingBannerSaysWhetherTheBattleIsPaused(bool inBattle, string expected)
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard (Player 2)"], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false, InBattle = inBattle };

        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, [], null, null)));

        Assert.Equal("Waiting for Halyard (Player 2) to rejoin.", banner.Title);
        Assert.Equal(expected, banner.Text);
    }

    /// <summary>An open question says that the battle is paused, to the person who answers and to everyone else.</summary>
    /// <param name="canAnswer">Whether this client may answer.</param>
    /// <param name="expected">The text the banner must show.</param>
    [Theory]
    [InlineData(true, "The battle is paused until you choose what their seat does.")]
    [InlineData(false, "The battle is paused. The host is deciding.")]
    public void AnOpenQuestionSaysThatTheBattleIsPaused(bool canAnswer, string expected)
    {
        var pause = new BannerPause { Paused = true, Cause = PauseCauseInput.WaitingForSeats, WaitedNames = ["Halyard (Player 2)"], QuestionOpen = true, CanAnswer = canAnswer, ResumedAfterEmpty = false, InBattle = true };

        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), pause, [], null, null)));

        Assert.Equal(expected, banner.Text);
    }
}
