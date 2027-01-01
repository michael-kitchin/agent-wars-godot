using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Channels;

namespace AgentWars.Host.Tests.Support;

/// <summary>A copy of the host program running as its own operating system process.</summary>
/// <remarks>
/// <para>Purpose: Lets the two-process test start the real program and read what it prints, with both output streams read at once.</para>
/// <para>When to use: Start one for the host and one for each joiner, and dispose each at the end.</para>
/// <para>Expected outcome: Every output line is kept. Disposal kills the process and its children if it is still running.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ChildProcess : IAsyncDisposable
{
    /// <summary>The folder of the host program's log file, or null for a mode that writes none.</summary>
    /// <remarks>
    /// <para>Purpose: A started host passes <c>--logs</c> with a folder of its own, so a test never leaves a file in the default folder.</para>
    /// <para>When to use: Made by <see cref="StartWith"/> and removed by <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: Null for a joiner or when the test passed its own <c>--logs</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TemporaryFolder? _logs;

    /// <summary>The process.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the exit code, and can be killed if the test fails.</para>
    /// <para>When to use: Through the waits and disposal of this class.</para>
    /// <para>Expected outcome: A started process, with both output streams redirected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Process _process;

    /// <summary>New output lines, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for a line, such as the one that names the port, without sleeping.</para>
    /// <para>When to use: Written by both stream readers and read by <see cref="WaitForLineAsync"/>.</para>
    /// <para>Expected outcome: Completed when both streams end, so a wait for a missing line fails instead of hanging.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();

    /// <summary>The two stream readers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets waits and disposal know when all output has been read, which can be after the process exits.</para>
    /// <para>When to use: Awaited by <see cref="WaitForExitAsync"/> and <see cref="DisposeAsync"/>.</para>
    /// <para>Expected outcome: One task for standard output and one for standard error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task[] _readers;

    /// <summary>The number of streams still being read.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the last reader to finish close the line queue.</para>
    /// <para>When to use: Decremented by each reader when its stream ends.</para>
    /// <para>Expected outcome: Reaches 0 when both streams have ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _openReaders = 2;

    /// <summary>Wraps a started process and begins reading both streams.</summary>
    /// <remarks>
    /// <para>Purpose: Prevents either stream from filling and blocking the program.</para>
    /// <para>When to use: From <see cref="Start"/>, with a process that has just started.</para>
    /// <para>Expected outcome: Both streams are read at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="process">The started process.</param>
    /// <param name="logs">The folder of its log file, or null.</param>
    private ChildProcess(Process process, TemporaryFolder? logs)
    {
        _process = process;
        _logs = logs;
        _readers = [Task.Run(() => ReadAsync(process.StandardOutput)), Task.Run(() => ReadAsync(process.StandardError))];
    }

    /// <summary>Every output line so far, from both streams.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check the final output.</para>
    /// <para>When to use: Read after the process exits.</para>
    /// <para>Expected outcome: A thread-safe queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<string> Output { get; } = new();

    /// <summary>Every output line so far, as the program wrote it, with its time stamp.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Output"/> and the lines that <see cref="WaitForLineAsync"/> reads have the time stamp of the host's log taken off, so a test can match the text that a line starts with. A test of the stamp itself reads this.</para>
    /// <para>When to use: Read after the process exits.</para>
    /// <para>Expected outcome: A thread-safe queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentQueue<string> RawOutput { get; } = new();

    /// <summary>The folder where the host program wrote its log file, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A test of the log file looks in it.</para>
    /// <para>When to use: After the program started.</para>
    /// <para>Expected outcome: The folder that was passed as <c>--logs</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? LogsFolder => _logs?.Path;

    /// <summary>The system's ID of the program.</summary>
    /// <remarks>
    /// <para>Purpose: A test that sends a stop signal needs it.</para>
    /// <para>When to use: While the program runs.</para>
    /// <para>Expected outcome: The ID of the started program.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ProcessId => _process.Id;

    /// <summary>Starts the host program with arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Runs <c>dotnet AgentWars.Host.dll</c> from the test's own folder, where the build copied it.</para>
    /// <para>When to use: Once for the host and once for each joiner.</para>
    /// <para>Expected outcome: A running child process whose environment holds no OpenRouter key, whatever the test run's own environment holds.</para>
    /// </remarks>
    /// <param name="arguments">The program's arguments, mode first.</param>
    /// <exception cref="InvalidOperationException">The process did not start.</exception>
    /// <exception cref="System.ComponentModel.Win32Exception">The dotnet command was not found.</exception>
    public static ChildProcess Start(params string[] arguments) => StartWith(null, arguments);

    /// <summary>Starts the host program with arguments and one more environment variable.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test give the program a password through its environment, the only way the console takes one.</para>
    /// <para>When to use: Once for the host and once for each joiner that needs the variable.</para>
    /// <para>Expected outcome: A running child process whose environment holds the variable.</para>
    /// </remarks>
    /// <param name="variable">The name and value of the variable, or null for none.</param>
    /// <param name="arguments">The program's arguments, mode first.</param>
    /// <exception cref="InvalidOperationException">The process did not start.</exception>
    /// <exception cref="System.ComponentModel.Win32Exception">The dotnet command was not found.</exception>
    public static ChildProcess StartWith((string Name, string Value)? variable, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        startInfo.Environment.Remove(AgentWars.Host.Runner.RunnerOptions.KeyVariable);
        if (variable is { } extra)
        {
            startInfo.Environment[extra.Name] = extra.Value;
        }

        startInfo.ArgumentList.Add("AgentWars.Host.dll");
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        // Every mode that writes a log file gets a folder of its own, so no test leaves a file in the default folder.
        TemporaryFolder? logs = arguments.Length > 0 && arguments[0] is "local" or "host" or "dedicated" && !arguments.Contains("--logs") ? new TemporaryFolder() : null;
        if (logs is not null)
        {
            startInfo.ArgumentList.Add("--logs");
            startInfo.ArgumentList.Add(logs.Path);
        }

        return new ChildProcess(Process.Start(startInfo) ?? throw new InvalidOperationException("The host program did not start."), logs);
    }

    /// <summary>Waits for a line that starts with a prefix.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the port from the listening line without sleeping.</para>
    /// <para>When to use: For a line the test needs before it can go on. Lines before the match are consumed, but stay in <see cref="Output"/>.</para>
    /// <para>Expected outcome: The matching line.</para>
    /// </remarks>
    /// <param name="prefix">The start of the line.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="InvalidOperationException">The output ended without the line.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<string> WaitForLineAsync(string prefix, CancellationToken cancellationToken)
    {
        while (await _lines.Reader.WaitToReadAsync(cancellationToken))
        {
            if (_lines.Reader.TryRead(out string? line) && line.StartsWith(prefix, StringComparison.Ordinal))
            {
                return line;
            }
        }

        throw new InvalidOperationException($"The output ended without a line starting with '{prefix}'.");
    }

    /// <summary>Waits for the process to exit and for all output to be read.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the test the exit code and the full output.</para>
    /// <para>When to use: Before checking <see cref="Output"/>, so no line is missing.</para>
    /// <para>Expected outcome: The exit code.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(_readers).WaitAsync(cancellationToken);
        return _process.ExitCode;
    }

    /// <summary>Waits until every program has ended well, and fails as soon as one has not.</summary>
    /// <remarks>
    /// <para>Purpose: The programs of a match wait for each other, so after one of them fails the rest would only run into the time limit, which hides the cause.</para>
    /// <para>When to use: For programs that must all exit with 0.</para>
    /// <para>Expected outcome: Every program exited with 0. Otherwise the test fails with the output of every program.</para>
    /// <para>Exceptions: An assertion failure for another exit code or when the token is cancelled.</para>
    /// </remarks>
    /// <param name="processes">The programs, in the order to name them.</param>
    /// <param name="cancellationToken">The time limit of the test.</param>
    public static async Task AllSucceedAsync(IReadOnlyList<ChildProcess> processes, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (Task<int> exit in Task.WhenEach(processes.Select(process => process.WaitForExitAsync(cancellationToken))))
            {
                int code = await exit;
                if (code != 0)
                {
                    Assert.Fail($"A program exited with {code}.{Environment.NewLine}{Describe(processes)}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            Assert.Fail($"The programs did not end in time.{Environment.NewLine}{Describe(processes)}");
        }
    }

    /// <summary>Writes out what every program has printed.</summary>
    /// <remarks>
    /// <para>Purpose: A failure on a check machine can be read only from its message.</para>
    /// <para>When to use: By <see cref="AllSucceedAsync"/>.</para>
    /// <para>Expected outcome: The lines of each program under its number and state, with their time stamps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="processes">The programs.</param>
    private static string Describe(IReadOnlyList<ChildProcess> processes) =>
        string.Join(Environment.NewLine, processes.SelectMany((process, index) => process.RawOutput.Prepend($"--- Program {index + 1} ({(process._process.HasExited ? $"exited with {process._process.ExitCode}" : "still running")}) ---")));

    /// <summary>Kills the process tree if it is still running.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no program running after a test.</para>
    /// <para>When to use: For every started process, however the test ended.</para>
    /// <para>Expected outcome: The process has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        await Task.WhenAll(_readers);
        _process.Dispose();
        _logs?.Dispose();
    }

    /// <summary>Matches the time of day that the host's log puts in front of each line.</summary>
    [GeneratedRegex(@"^\d\d:\d\d:\d\d\.\d{3} ", RegexOptions.CultureInvariant)]
    private static partial Regex Stamp();

    /// <summary>Reads one stream line by line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every line and queues it for waits.</para>
    /// <para>When to use: Run for each stream.</para>
    /// <para>Expected outcome: Completes the queue when both readers are done.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reader">The stream to read.</param>
    private async Task ReadAsync(StreamReader reader)
    {
        while (await reader.ReadLineAsync() is { } raw)
        {
            string line = Stamp().Replace(raw, string.Empty, 1);
            RawOutput.Enqueue(raw);
            Output.Enqueue(line);
            await _lines.Writer.WriteAsync(line);
        }

        if (Interlocked.Decrement(ref _openReaders) == 0)
        {
            _lines.Writer.TryComplete();
        }
    }
}
