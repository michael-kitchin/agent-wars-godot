using AgentWars.Presentation.Network;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks the sentence under the result for each way a guest's connection ends.</summary>
/// <remarks>
/// <para>Purpose: Every cause must say what happened and what the guest can do, and none may go on waiting for the next lobby.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ResultEndTextTests
{
    /// <summary>A seat that the host released or removed is no longer kept, and the guest may join again or leave.</summary>
    [Theory]
    [InlineData(ConnectionEndCause.Removed)]
    [InlineData(ConnectionEndCause.NoSeat)]
    public void ASeatThatIsNotKeptSaysSoAndOffersAnotherSeat(ConnectionEndCause cause)
    {
        string text = ResultEndText.Of(cause);

        Assert.Contains("no longer kept", text, StringComparison.Ordinal);
        Assert.Contains("join again for another seat", text, StringComparison.Ordinal);
        Assert.Contains("title screen", text, StringComparison.Ordinal);
    }

    /// <summary>Retries that ran out say so with the connection end's title and offer Recent games.</summary>
    [Fact]
    public void RetriesThatRanOutSaySoAndOfferRecentGames()
    {
        string text = ResultEndText.Of(ConnectionEndCause.GaveUp);

        Assert.StartsWith(ConnectionEndText.Of(ConnectionEndCause.GaveUp).Title, text, StringComparison.Ordinal);
        Assert.Contains("Recent games", text, StringComparison.Ordinal);
    }

    /// <summary>A host that left, stopped, or closed the game is named with the connection end's title and the way back to the title screen.</summary>
    [Theory]
    [InlineData(ConnectionEndCause.HostLeft)]
    [InlineData(ConnectionEndCause.HostStopped)]
    [InlineData(ConnectionEndCause.MatchOver)]
    [InlineData(ConnectionEndCause.Replaced)]
    [InlineData(ConnectionEndCause.Lost)]
    public void AHostThatIsGoneIsNamedWithTheWayBack(ConnectionEndCause cause)
    {
        string text = ResultEndText.Of(cause);

        Assert.StartsWith(ConnectionEndText.Of(cause).Title, text, StringComparison.Ordinal);
        Assert.Contains("title screen", text, StringComparison.Ordinal);
    }

    /// <summary>An error on the host reads its sentence, names the log and gives the way out.</summary>
    [Fact]
    public void AnErrorOnTheHostNamesTheLogAndTheWayOut()
    {
        string text = ResultEndText.Of(ConnectionEndCause.HostFailed);

        Assert.Equal("An error on the host ended the match. The host's log has the details. Leave from the game menu to go back to the title screen.", text);
    }

    /// <summary>No cause waits for the next lobby, and the result then offers the solo setup with the sentence.</summary>
    [Fact]
    public void NoCauseWaitsAndTheSetupShowsWithTheSentence()
    {
        foreach (ConnectionEndCause cause in Enum.GetValues<ConnectionEndCause>())
        {
            NetworkResultBar? bar = NetworkResultBar.Of(true, false, cause);

            Assert.NotNull(bar);
            Assert.DoesNotContain("Waiting for the host", bar.Text, StringComparison.Ordinal);
            Assert.True(NetworkResultBar.OffersSoloSetup(bar));
        }
    }
}
