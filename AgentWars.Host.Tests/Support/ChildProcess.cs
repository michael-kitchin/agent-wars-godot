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
    /// <para>Purpose: Waited on and killed.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: Started by <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Process _process;

    /// <summary>New output lines, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for a line such as the listening line.</para>
    /// <para>When to use: Written by the readers.</para>
    /// <para>Expected outcome: A queue completed when both streams end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();

    /// <summary>The two stream readers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test wait until all output has been read.</para>
    /// <para>When to use: The test runner calls it with the rest of the suite.</para>
    /// <para>Expected outcome: Set once.</para>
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
    /// <para>When to use: Called by <see cref="Start"/>.</para>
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

    /// <summary>Starts the host program with arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Runs <c>dotnet AgentWars.Host.dll</c> from the test's own folder, where the build copied it.</para>
    /// <para>When to use: Called by the two-process test.</para>
    /// <para>Expected outcome: A running child process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The program's arguments, mode first.</param>
    public static ChildProcess Start(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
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
    /// <para>When to use: Called by the two-process test.</para>
    /// <para>Expected outcome: The matching line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prefix">The start of the line.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    /// <exception cref="InvalidOperationException">The output ended without the line.</exception>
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
    /// <para>When to use: Called by the two-process test.</para>
    /// <para>Expected outcome: The exit code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cancellationToken">Ends the wait.</param>
    public async Task<int> WaitForExitAsync(CancellationToken cancellationToken)
    {
        await _process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(_readers).WaitAsync(cancellationToken);
        return _process.ExitCode;
    }

    /// <summary>Kills the process tree if it is still running.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves no program running after a test.</para>
    /// <para>When to use: Called at the end of the test.</para>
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
