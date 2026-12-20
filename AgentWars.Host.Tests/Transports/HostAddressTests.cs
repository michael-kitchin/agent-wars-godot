using AgentWars.Core.Network;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Checks the reading of a host name or address with a port.</summary>
/// <remarks>
/// <para>Purpose: What a player types must be read once and refused when it is odd, before any socket code sees it.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostAddressTests
{
    /// <summary>The accepted forms read to the right host and port.</summary>
    /// <param name="text">What was typed.</param>
    /// <param name="host">The host that is read.</param>
    /// <param name="port">The port that is read.</param>
    [Theory]
    [InlineData("example.org", "example.org", 47800)]
    [InlineData("Example-1.org:9000", "Example-1.org", 9000)]
    [InlineData("192.168.1.20", "192.168.1.20", 47800)]
    [InlineData("192.168.1.20:65535", "192.168.1.20", 65535)]
    [InlineData("[::1]", "::1", 47800)]
    [InlineData("[2001:db8::7]:1", "2001:db8::7", 1)]
    [InlineData("  host  ", "host", 47800)]
    public void AcceptedFormsAreRead(string text, string host, int port)
    {
        Assert.True(HostAddress.TryParse(text, 47800, out HostAddress address));
        Assert.Equal(new HostAddress(host, port), address);
    }

    /// <summary>Odd text is refused.</summary>
    /// <param name="text">What was typed.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("::1")]
    [InlineData("2001:db8::7:80")]
    [InlineData("[::1")]
    [InlineData("[::1]x")]
    [InlineData("[::1%3]")]
    [InlineData("[1.2.3.4]")]
    [InlineData("host:")]
    [InlineData("host:0")]
    [InlineData("host:65536")]
    [InlineData("host:-1")]
    [InlineData("host:1:2")]
    [InlineData("1.2.3")]
    [InlineData("1.2.3.4.5")]
    [InlineData("999.1.1.1")]
    [InlineData("-host.org")]
    [InlineData("host_name")]
    [InlineData("a..b")]
    [InlineData("http://host")]
    [InlineData("host/path")]
    public void OddTextIsRefused(string? text)
    {
        Assert.False(HostAddress.TryParse(text, 47800, out HostAddress address));
        Assert.Equal(default, address);
    }

    /// <summary>The longest text that is read is 255 characters, and a label has at most 63.</summary>
    [Fact]
    public void LengthIsBounded()
    {
        string label = new('a', 63);
        string longest = string.Join('.', label, label, label, new string('b', 61));
        Assert.Equal(253, longest.Length);
        Assert.True(HostAddress.TryParse(longest, 47800, out _));
        Assert.False(HostAddress.TryParse(longest + ":99999999999999999999", 47800, out _));
        Assert.False(HostAddress.TryParse(new string('a', 256), 47800, out _));
        Assert.False(HostAddress.TryParse(new string('a', 64), 47800, out _));
    }

    /// <summary>A default port outside the range is refused.</summary>
    [Fact]
    public void ABadDefaultPortIsRefused() => Assert.False(HostAddress.TryParse("host", 0, out _));
}
