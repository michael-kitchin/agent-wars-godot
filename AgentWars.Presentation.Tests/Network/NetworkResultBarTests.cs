using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks what the results screen of a network match offers.</summary>
/// <remarks>
/// <para>Purpose: Checks which role gets the New match button, which waits, and when nothing shows.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NetworkResultBarTests
{
    /// <summary>The host player gets the New match button.</summary>
    [Fact]
    public void TheHostGetsNewMatch()
    {
        NetworkResultBar? bar = NetworkResultBar.Of(true, true, false);

        Assert.NotNull(bar);
        Assert.True(bar.HasNewMatch);
    }

    /// <summary>A guest waits while connected and gets nothing once the connection ended.</summary>
    [Fact]
    public void AGuestWaitsWhileConnectedAndGetsNothingAfterTheEnd()
    {
        NetworkResultBar? waiting = NetworkResultBar.Of(true, false, false);

        Assert.NotNull(waiting);
        Assert.False(waiting.HasNewMatch);
        Assert.Contains("Waiting for the host", waiting.Text, StringComparison.Ordinal);
        Assert.Null(NetworkResultBar.Of(true, false, true));
    }

    /// <summary>A match in this process alone shows no strip.</summary>
    [Fact]
    public void SoloPlayShowsNoStrip() => Assert.Null(NetworkResultBar.Of(false, true, false));

    /// <summary>The result keeps the solo setup only when no strip is on offer, so New game cannot end a match for the other players.</summary>
    [Fact]
    public void TheSoloSetupIsOfferedOnlyWithoutAStrip()
    {
        Assert.True(NetworkResultBar.OffersSoloSetup(NetworkResultBar.Of(false, true, false)));
        Assert.True(NetworkResultBar.OffersSoloSetup(NetworkResultBar.Of(true, false, true)));
        Assert.False(NetworkResultBar.OffersSoloSetup(NetworkResultBar.Of(true, true, false)));
        Assert.False(NetworkResultBar.OffersSoloSetup(NetworkResultBar.Of(true, false, false)));
    }
}
