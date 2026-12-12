namespace HexToy.Logic.Tests;

/// <summary>Checks the wire-format contract of <see cref="PeerMessageCodec"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves a message survives a round trip as one line, and that bad lines are rejected.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class PeerMessageCodecTests
{
    /// <summary>Checks the round trip and the exact one-line text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves enums travel as names and no line break appears.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: The same message after decoding, from the expected text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EncodesToOneLineAndRoundTrips()
    {
        var message = new PeerMessage { Kind = PeerMessageKind.Ready, Sender = PeerRole.Host };

        string line = PeerMessageCodec.Encode(message);

        Assert.Equal("{\"kind\":\"Ready\",\"sender\":\"Host\"}", line);
        Assert.Equal(message, PeerMessageCodec.Decode(line));
    }

    /// <summary>Checks that each kind of bad line is rejected.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a peer cannot slip in broken, incomplete or numeric input.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/> for each line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"kind\":\"Ready\"}")]
    [InlineData("{\"sender\":\"Host\"}")]
    [InlineData("{\"kind\":\"Goodbye\",\"sender\":\"Host\"}")]
    [InlineData("{\"kind\":0,\"sender\":\"Host\"}")]
    public void RejectsBadLines(string line) =>
        Assert.Throws<FormatException>(() => PeerMessageCodec.Decode(line));
}
