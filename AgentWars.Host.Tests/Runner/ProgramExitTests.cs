using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of how each way the host program ends maps to a line and an exit code.</summary>
/// <remarks>
/// <para>Purpose: Proves each row of the mapping, the order that decides between rows, and that a cancel and a fault that was logged already write no stack.</para>
/// <para>When to use: Run them after a change to <see cref="ProgramExit"/> or to the exceptions that it maps.</para>
/// <para>Expected outcome: Each test passes and reads the log through a capture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class ProgramExitTests
{
    /// <summary>A match that cannot be loaded gives its sentence, then the usage, with code 2.</summary>
    [Fact]
    public void ARefusedLoadGivesCodeTwoWithTheUsage()
    {
        using var log = new CapturedLog();

        int code = ProgramExit.Report(new LoadRefusedException("The file is damaged."));

        Assert.Equal(2, code);
        Assert.Equal("The match cannot be loaded: The file is damaged.", log.Lines[0]);
        Assert.Equal(RunnerOptions.UsageText, log.Lines[1]);
    }

    /// <summary>A refused join and a refused listener give their sentence alone, with code 1.</summary>
    [Fact]
    public void ARefusedJoinAndARefusedListenerGiveTheirSentenceAlone()
    {
        using var log = new CapturedLog();

        int join = ProgramExit.Report(new JoinRefusedException("The password is wrong."));
        int listen = ProgramExit.Report(new ListenRefusedException("Port 1 is already in use on this computer. Choose another port."));

        Assert.Equal([1, 1], [join, listen]);
        Assert.Equal(["The password is wrong.", "Port 1 is already in use on this computer. Choose another port."], log.Lines);
    }

    /// <summary>A stop that was asked for is one line with no stack, with code 1.</summary>
    [Fact]
    public void ACancelIsOneLineWithNoStack()
    {
        using var log = new CapturedLog();
        OperationCanceledException cancelled = Thrown(new OperationCanceledException("stop"));

        int code = ProgramExit.Report(cancelled);

        Assert.Equal(1, code);
        Assert.Equal("The match was cancelled", Assert.Single(log.Lines));
    }

    /// <summary>A fault that was logged above is noted in one line with no stack, also when a dedicated host wrapped it.</summary>
    [Fact]
    public void AFaultThatWasLoggedAlreadyIsNotedInOneLine()
    {
        using var log = new CapturedLog();
        InvalidOperationException marked = Thrown(new InvalidOperationException("The match ended by a fault, which is logged above."));
        LoggedFaults.Mark(marked);

        int code = ProgramExit.Report(marked);

        Assert.Equal(1, code);
        string line = Assert.Single(log.Lines);
        Assert.Equal("The program stops because of the fault logged above", line);
        Assert.DoesNotContain("   at ", line, StringComparison.Ordinal);
    }

    /// <summary>Any other exception is logged whole, with code 1.</summary>
    [Fact]
    public void AnythingElseIsLoggedWhole()
    {
        using var log = new CapturedLog();

        int code = ProgramExit.Report(Thrown(new InvalidOperationException("A test fault")));

        Assert.Equal(1, code);
        string line = Assert.Single(log.Lines);
        Assert.StartsWith("The match failed: ", line, StringComparison.Ordinal);
        Assert.Contains("   at ", line, StringComparison.Ordinal);
    }

    /// <summary>Throws and catches an exception, so that it has a stack.</summary>
    /// <typeparam name="TException">The exception's type.</typeparam>
    /// <param name="exception">The exception.</param>
    private static TException Thrown<TException>(TException exception)
        where TException : Exception
    {
        try
        {
            throw exception;
        }
        catch (TException caught)
        {
            return caught;
        }
    }
}
