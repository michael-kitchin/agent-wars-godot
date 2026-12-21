using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Threading.Channels;

namespace AgentWars.Host.Tests.Support;

/// <summary>A copy of the host program running as its own operating system process.</summary>
/// <remarks>
/// <para>Purpose: Lets the two-process test start the real program and read what it prints, with both output streams read at once.</para>
/// <para>When to use: Start one for the host and one for each joiner, and dispose each at the end.</para>
/// <para>Expected outcome: Every output line is kept. Disposal kills the process and its children if it is still running.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ChildProcess : IAsyncDisposable
{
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
    private ChildProcess(Process process)
    {
        _process = process;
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

        return new ChildProcess(Process.Start(startInfo) ?? throw new InvalidOperationException("The host program did not start."));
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
    }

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
        while (await reader.ReadLineAsync() is { } line)
        {
            Output.Enqueue(line);
            await _lines.Writer.WriteAsync(line);
        }

        if (Interlocked.Decrement(ref _openReaders) == 0)
        {
            _lines.Writer.TryComplete();
        }
    }
}
