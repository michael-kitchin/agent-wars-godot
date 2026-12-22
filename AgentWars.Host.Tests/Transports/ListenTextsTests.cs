using System.Net.Sockets;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests of the sentences for a listener that could not be opened.</summary>
/// <remarks>
/// <para>Purpose: Proves that each cause has its own sentence, that the sentence names the port, and that none holds an address.</para>
/// <para>When to use: Run them after a change to <see cref="ListenTexts"/>.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ListenTextsTests
{
    /// <summary>A busy port says so, with the same words as the client's dialog.</summary>
    [Fact]
    public void ABusyPortIsOneSentence() =>
        Assert.Equal("Port 47800 is already in use on this computer. Choose another port.", ListenTexts.For(SocketError.AddressAlreadyInUse, 47800));

    /// <summary>A port that the system refuses says so.</summary>
    [Fact]
    public void ARefusedPortIsOneSentence() =>
        Assert.Equal("This computer does not let the host listen on port 80. Choose another port.", ListenTexts.For(SocketError.AccessDenied, 80));

    /// <summary>Any other failure names the port and the error code.</summary>
    [Fact]
    public void AnyOtherFailureNamesThePortAndTheCode() =>
        Assert.Equal("The host could not listen on port 47800 (NetworkDown).", ListenTexts.For(SocketError.NetworkDown, 47800));

    /// <summary>No sentence holds an address.</summary>
    [Fact]
    public void NoSentenceHoldsAnAddress()
    {
        foreach (SocketError error in new[] { SocketError.AddressAlreadyInUse, SocketError.AccessDenied, SocketError.NetworkDown })
        {
            Assert.DoesNotContain("127.0.0.1", ListenTexts.For(error, 1), StringComparison.Ordinal);
        }
    }
}
