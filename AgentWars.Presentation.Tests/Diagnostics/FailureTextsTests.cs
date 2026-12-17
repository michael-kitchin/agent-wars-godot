using AgentWars.Core.Storage;
using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks the sentences for a failed start.</summary>
/// <remarks>
/// <para>Purpose: A match-file failure, a map failure and a cancel read differently, and each failure points to the log.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The right sentence for each exception chain.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FailureTextsTests
{
    /// <summary>No failure and an ordinary one are map problems.</summary>
    /// <remarks>
    /// <para>Purpose: The default sentence names the map's data.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The map sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrdinaryFailuresAreMapProblems()
    {
        Assert.Equal(FailureTexts.MapProblem, FailureTexts.ForStart(null));
        Assert.Equal(FailureTexts.MapProblem, FailureTexts.ForStart(new IOException()));
    }

    /// <summary>A cancel inside an aggregate is a cancel.</summary>
    /// <remarks>
    /// <para>Purpose: A task that was cancelled throws an aggregate.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cancel sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACancelIsACancel()
    {
        Assert.Equal(FailureTexts.StartCancelled, FailureTexts.ForStart(new AggregateException(new OperationCanceledException())));
    }

    /// <summary>A match-file failure is found anywhere in the chain.</summary>
    /// <remarks>
    /// <para>Purpose: The match file wraps the system's error, so the base exception alone would miss it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The match-file sentence for each shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMatchFileFailureIsFoundInTheChain()
    {
        Assert.Equal(FailureTexts.MatchFileProblem, FailureTexts.ForStart(new AggregateException(new MatchStorageException("m", new IOException()))));
        Assert.Equal(FailureTexts.MatchFileProblem, FailureTexts.ForStart(new MatchStorageException("m")));
        Assert.Equal(FailureTexts.MatchFileProblem, FailureTexts.ForStart(new InvalidOperationException("outer", new MatchStorageException("m", new IOException()))));
    }

    /// <summary>Every failure sentence points to the log.</summary>
    /// <remarks>
    /// <para>Purpose: The player is told where the details are.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All but the cancel end with the same words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySentenceButTheCancelPointsToTheLog()
    {
        string[] sentences = [FailureTexts.MatchFileProblem, FailureTexts.MapProblem, FailureTexts.MatchStopped, FailureTexts.Unexpected];
        Assert.All(sentences, sentence => Assert.EndsWith("The log has the details.", sentence, StringComparison.Ordinal));
        Assert.DoesNotContain("log", FailureTexts.StartCancelled, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Something went wrong. The log has the details.", FailureTexts.Unexpected);
    }
}
