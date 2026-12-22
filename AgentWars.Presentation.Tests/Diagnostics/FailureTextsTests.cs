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


    /// <summary>A load names its problem, and none of the sentences names a path.</summary>
    /// <remarks>
    /// <para>Purpose: The player can act on a refused file, a seat list that does not fit, or a file with more than one player.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentence of the file problem, the two seat sentences, the cancel sentence, and the general one for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadGivesTheSentenceOfItsProblem()
    {
        foreach (MatchFileProblem problem in Enum.GetValues<MatchFileProblem>())
        {
            Assert.Equal(MatchFileMessages.For(problem), FailureTexts.ForLoad(new AggregateException(new MatchStorageException("C:/private/save.sqlite", problem))));
        }

        Assert.Equal("This file is a recording of the Electron version of Agent Wars. Open it with Watch a recording.", FailureTexts.ForLoad(new MatchStorageException("x", MatchFileProblem.ElectronRecording)));
                Assert.Equal("This match has more than one player. Choose the seats for the AI with ai-seats=.", FailureTexts.ForLoad(new ArgumentException("x", "load")));
        Assert.Equal("The seats named for this match do not fit it.", FailureTexts.ForLoad(new ArgumentException("x", "seat")));
        Assert.Equal("The seats named for this match do not fit it.", FailureTexts.ForLoad(new InvalidOperationException("o", new ArgumentException("x", "aiSeats"))));
        Assert.Equal(FailureTexts.StartCancelled, FailureTexts.ForLoad(new OperationCanceledException()));
        Assert.Equal("The saved game could not be loaded. The log has the details.", FailureTexts.ForLoad(new IOException("C:/private/save.sqlite")));
        Assert.Equal(FailureTexts.LoadProblem, FailureTexts.ForLoad(null));
        Assert.Equal(FailureTexts.LoadProblem, FailureTexts.ForLoad(new MatchStorageException("C:/private/save.sqlite")));
    }
}
