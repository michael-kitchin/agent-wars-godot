using AgentWars.Host.Runner;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks the limits on connections that have not finished their handshake.</summary>
/// <remarks>
/// <para>Purpose: One stranger who opens silent connections must not use up the places that everybody else needs.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HandshakeLimiterTests
{
    /// <summary>One address gets four places and the fifth connection from it is refused, while another address is still served.</summary>
    [Fact]
    public void OneAddressCannotTakeMoreThanFourPlaces()
    {
        var limiter = new HandshakeLimiter();
        for (int index = 0; index < SecureChannelSettings.MaxHandshakesPerAddress; index++)
        {
            Assert.True(limiter.TryEnter("4:10.0.0.1"));
        }

        Assert.False(limiter.TryEnter("4:10.0.0.1"));
        Assert.True(limiter.TryEnter("4:10.0.0.2"));
        Assert.Equal(5, limiter.Running);
    }

    /// <summary>All eight places are used up by two strangers, and the ninth connection is refused whoever it is.</summary>
    [Fact]
    public void TheTotalIsEightAtOnce()
    {
        var limiter = new HandshakeLimiter();
        for (int index = 0; index < 4; index++)
        {
            Assert.True(limiter.TryEnter("a"));
            Assert.True(limiter.TryEnter("b"));
        }

        Assert.False(limiter.TryEnter("c"));
    }

    /// <summary>A place that is given back can be used again, and an address with no handshake is forgotten.</summary>
    [Fact]
    public void LeavingFreesThePlaceAndForgetsTheAddress()
    {
        var limiter = new HandshakeLimiter();
        for (int index = 0; index < SecureChannelSettings.MaxHandshakesPerAddress; index++)
        {
            Assert.True(limiter.TryEnter("a"));
        }

        limiter.Leave("a");

        Assert.True(limiter.TryEnter("a"));
        for (int index = 0; index < SecureChannelSettings.MaxHandshakesPerAddress; index++)
        {
            limiter.Leave("a");
        }

        Assert.Equal(0, limiter.Running);
        limiter.Leave("a");
        Assert.Equal(0, limiter.Running);
    }
}
