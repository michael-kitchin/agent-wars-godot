using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests of the sentences that a connection's end reads.</summary>
/// <remarks>
/// <para>Purpose: Proves how the sentence of a failed match is worded, which player reads it, and that its token is forgotten.</para>
/// <para>When to use: Run them after a change to <see cref="RemoteTexts"/>.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RemoteTextsTests
{
    /// <summary>A failed match says that an error ended it and names the log.</summary>
    [Fact]
    public void AFailedMatchPointsToTheHostsLog()
    {
        string text = RemoteTexts.For(GoodbyeReason.HostFailed);

        Assert.Contains("error on the host", text, StringComparison.Ordinal);
        Assert.Contains("log", text, StringComparison.Ordinal);
    }

    /// <summary>The player whose own computer ran the match reads the client's sentence, so no sentence is given for a failed match.</summary>
    [Fact]
    public void ForStoppedGivesNothingForAFailedMatchAndTheSentenceForTheOthers()
    {
        Assert.Null(RemoteTexts.ForStopped(GoodbyeReason.HostFailed));
        Assert.Equal(RemoteTexts.For(GoodbyeReason.HostLeft), RemoteTexts.ForStopped(GoodbyeReason.HostLeft));
    }

    /// <summary>A guest of a failed match forgets the token, because the match cannot be rejoined.</summary>
    [Fact]
    public void AFailedMatchMakesTheTokenWorthless() => Assert.True(RemoteTexts.ForgetsToken(GoodbyeReason.HostFailed));
}
