using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Tests the exit codes of the host program.</summary>
/// <remarks>
/// <para>Purpose: Proves a command line that cannot be played ends with the usage line and exit code 2, and a match that is played ends with 0.</para>
/// <para>When to use: Runs only in the full test run, because it starts operating system processes.</para>
/// <para>Expected outcome: The exit codes and the usage line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Trait("Category", "TwoProcess")]
public sealed class ExitCodeTests
{
    /// <summary>A line the program cannot play gives the usage line and exit code 2.</summary>
    /// <remarks>
    /// <para>Purpose: Proves bad options, an unknown map and too many seats are usage errors.</para>
    /// <para>When to use: Run it after a change to the command line.</para>
    /// <para>Expected outcome: Exit code 2 and a line that starts with Usage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments, separated by spaces.</param>
    [Theory]
    [InlineData("local --map atlantis")]
    [InlineData("local --seats human,ai,ai,ai,ai --map western_europe")]
    [InlineData("local --data /no/such/folder/anywhere")]
    [InlineData("local --turns 0")]
    public async Task UnplayableLineGivesUsageAndCodeTwo(string arguments)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromMinutes(5));
        await using ChildProcess process = ChildProcess.Start(arguments.Split(' '));

        int code = await process.WaitForExitAsync(limit.Token);

        Assert.Equal(2, code);
        Assert.Contains(process.Output, line => line.Contains("Usage:", StringComparison.Ordinal));
    }

    /// <summary>A load that cannot happen, or a load option that does not fit, ends with one sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the console shows no exception type and no stack trace, which would show the build machine's folders, for a refused load.</para>
    /// <para>When to use: Run it after a change to the load options or the program's error handling.</para>
    /// <para>Expected outcome: Exit code 2, the usage line, and no line that starts a stack trace or names an exception type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments, separated by spaces.</param>
    [Theory]
    [InlineData("local --load no-such-file.sqlite")]
    [InlineData("local --ai-seats 2")]
    public async Task RefusedLoadShowsOneSentence(string arguments)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromMinutes(5));
        using var folder = new TemporaryFolder();
        await using ChildProcess process = ChildProcess.Start([.. arguments.Split(' '), "--matches", folder.Path]);

        int code = await process.WaitForExitAsync(limit.Token);

        Assert.Equal(2, code);
        Assert.Contains(process.Output, line => line.Contains("Usage:", StringComparison.Ordinal));
        Assert.DoesNotContain(process.Output, line => line.TrimStart().StartsWith("at ", StringComparison.Ordinal) || line.Contains("Exception", StringComparison.Ordinal));
    }

    /// <summary>A short match on a real map exits with 0 and logs each human seat's finish.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the documented console run: one finished line for each human seat and one for the match.</para>
    /// <para>When to use: Run it after a change to the runner.</para>
    /// <para>Expected outcome: Exit code 0 and the log lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task PlayedMatchExitsWithZero()
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        using var folder = new TemporaryFolder();
        await using ChildProcess process = ChildProcess.Start("local", "--seats", "human,ai,human", "--map", "western_europe", "--turns", "3", "--matches", folder.Path);

        int code;
        try
        {
            code = await process.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            // A time-out must show where the program stopped, so its lines are the failure's text.
            throw new Xunit.Sdk.XunitException("The program did not exit in time. Its output so far:\n" + string.Join('\n', process.Output));
        }

        Assert.Equal(0, code);
        Assert.Contains(process.Output, line => line.Contains("seat1 finished 3 turns", StringComparison.Ordinal));
        Assert.Contains(process.Output, line => line.Contains("seat3 finished 3 turns", StringComparison.Ordinal));
        Assert.Contains(process.Output, line => line.Contains("Match finished after 3 turns", StringComparison.Ordinal));
        Assert.Contains(process.Output, line => line.Contains("Match database: ", StringComparison.Ordinal));
        Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));

        // The log reads like the client's: a time on each line, a header, and a file in the folder that --logs names.
        Assert.All(process.RawOutput, line => Assert.Matches(@"^\d\d:\d\d:\d\d\.\d{3} ", line));
        string file = Assert.Single(Directory.GetFiles(process.LogsFolder!, "host-*.log"));
        string text = File.ReadAllText(file);
        Assert.Contains("Agent Wars ", text, StringComparison.Ordinal);
        Assert.Contains("started ", text, StringComparison.Ordinal);
        Assert.Contains("seat1 finished 3 turns", text, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', text);
    }

    /// <summary>A match folder that cannot be made ends the program with code one and plays no turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a storage problem at the start is reported and ends the program.</para>
    /// <para>When to use: Run it after a change to the program or the storage.</para>
    /// <para>Expected outcome: Exit code 1, a line that names the folder (with the home folder hidden), and no turn played.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task UnusableMatchFolderGivesCodeOneAndPlaysNoTurn()
    {
        using var folder = new TemporaryFolder();
        string blocker = Path.Combine(folder.Path, "blocker");
        await File.WriteAllTextAsync(blocker, "x", TestContext.Current.CancellationToken);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        await using ChildProcess process = ChildProcess.Start("local", "--seats", "human,ai", "--map", "western_europe", "--turns", "3", "--matches", blocker);

        int code = await process.WaitForExitAsync(limit.Token);

        Assert.Equal(1, code);
        // The log hides the home folder, so the line may start the path with a tilde and always ends it as the folder's own name does.
        string tail = Path.Combine(Path.GetFileName(folder.Path), "blocker");
        Assert.Contains(process.Output, line => line.Contains(tail, StringComparison.Ordinal));
        Assert.DoesNotContain(process.Output, line => line.Contains("finished", StringComparison.Ordinal));
    }
}
