using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Every way that a connection ends is worded and offers a way out.</summary>
/// <remarks>
/// <para>Purpose: A removed or cut-off player must never find an ordinary match on screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each cause has a title, a sentence and Leave match, in the banner and the view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConnectionEndTextTests
{
    /// <summary>Goes through every cause, so a new one without words fails here.</summary>
    /// <remarks>
    /// <para>Purpose: Every cause has words and Leave.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold for every value of the enumeration, and the banner carries the same words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryCauseSaysWhatHappenedAndOffersLeave()
    {
        foreach (ConnectionEndCause cause in Enum.GetValues<ConnectionEndCause>())
        {
            ConnectionEndView view = ConnectionEndText.Of(cause);
            Assert.False(string.IsNullOrWhiteSpace(view.Title), cause.ToString());
            Assert.False(string.IsNullOrWhiteSpace(view.Text), cause.ToString());
            Assert.Equal("Leave match", view.LeaveLabel);
            Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Ended, 0, 10, cause), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, null)));
            Assert.Equal(BannerKind.Ended, banner.Kind);
            Assert.Equal(view.Title, banner.Title);
            Assert.Equal(view.Text, banner.Text);
            Assert.Equal(BannerAction.LeaveMatch, banner.Action);
            Assert.Equal("Leave match", banner.ActionLabel);
        }
    }

    /// <summary>The causes are worded apart, and only giving up offers another try.</summary>
    /// <remarks>
    /// <para>Purpose: Two causes that read the same would hide what happened, and a removed player has nothing to retry.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every title is different, and only the cause of a lost connection can retry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TitlesDifferAndOnlyGivingUpCanRetry()
    {
        ConnectionEndCause[] causes = Enum.GetValues<ConnectionEndCause>();
        Assert.Equal(causes.Length, causes.Select(cause => ConnectionEndText.Of(cause).Title).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal([ConnectionEndCause.GaveUp], causes.Where(cause => ConnectionEndText.Of(cause).CanRetry));
    }

    /// <summary>The causes that come from a goodbye carry the host's reason names.</summary>
    /// <remarks>
    /// <para>Purpose: The client maps a goodbye to the cause with the same name, and the host tests pin the same list of reasons.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The seven reasons come first, then the two ends with no goodbye.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGoodbyeCausesKeepTheHostsNames()
    {
        Assert.Equal(["HostLeft", "MatchOver", "Removed", "Replaced", "HostStopped", "NoSeat", "HostFailed", "GaveUp", "Lost"], Enum.GetValues<ConnectionEndCause>().Select(cause => cause.ToString()));
    }

    /// <summary>An error on the host is worded with the log and the way out.</summary>
    [Fact]
    public void AnErrorOnTheHostPointsToItsLog()
    {
        ConnectionEndView view = ConnectionEndText.Of(ConnectionEndCause.HostFailed);

        Assert.Equal("An error on the host ended the match.", view.Title);
        Assert.Equal("The host's log has the details. Leave to go back to the title screen.", view.Text);
        Assert.False(view.CanRetry);
    }

    /// <summary>An end with no known cause is still worded.</summary>
    /// <remarks>
    /// <para>Purpose: A banner for an ended connection never reads empty.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The lost-connection words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEndWithNoCauseReadsAsALostConnection()
    {
        Banner banner = Assert.Single(MatchBanners.Of(new MatchBannersInput(new BannerConnection(ConnectionStateInput.Ended, 0, 10, null), new BannerPause { Paused = false, Cause = PauseCauseInput.None, WaitedNames = [], QuestionOpen = false, CanAnswer = false, ResumedAfterEmpty = false }, [], null, null)));
        Assert.Equal("The connection to the host was lost.", banner.Title);
    }
}
