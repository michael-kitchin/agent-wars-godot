using System.Globalization;
using System.Text;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>The log file of one run of the host program.</summary>
/// <remarks>
/// <para>Purpose: Keeps what the console shows in a file that an operator can find and send. The newest five files stay, so a folder never grows without end.</para>
/// <para>When to use: One for each run of <c>local</c>, <c>host</c> and <c>dedicated</c>, made by <see cref="Open"/>. A joiner writes none.</para>
/// <para>Expected outcome: A UTF-8 file with no byte order mark and <c>\n</c> line ends, named <c>host-&lt;UTC yyyyMMdd-HHmmss&gt;-&lt;process id&gt;.log</c>, opened so that it can be read while the host runs. Every line is flushed at once.</para>
/// <para>Exceptions: None after <see cref="Open"/>. A write that fails turns the file off.</para>
/// </remarks>
public sealed class HostLogFile : IDisposable
{
    /// <summary>How many files stay when a new one is made: the newest four, and the new one.</summary>
    private const int KeptBefore = 4;

    /// <summary>Guards the writer.</summary>
    private readonly Lock _lock = new();

    /// <summary>The writer, or null once the file is off.</summary>
    private StreamWriter? _writer;

    /// <summary>Whether <see cref="Dispose"/> closed the file on purpose, which is not a failure.</summary>
    private bool _closed;

    /// <summary>Wraps an open writer.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="writer">The writer.</param>
    private HostLogFile(string path, StreamWriter writer)
    {
        Path = path;
        _writer = writer;
    }

    /// <summary>The file's path.</summary>
    public string Path { get; }

    /// <summary>Whether the file was closed on purpose, so a later line that finds it off is no failure.</summary>
    public bool WasClosed
    {
        get
        {
            lock (_lock)
            {
                return _closed;
            }
        }
    }

    /// <summary>Wraps a writer that the caller opened, for a test that needs a file that fails.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="writer">The writer.</param>
    internal static HostLogFile Wrap(string path, StreamWriter writer) => new(path, writer);

    /// <summary>Makes the folder, cleans out the old files and opens the new one.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each run a file of its own.</para>
    /// <para>When to use: Once at the start of a run.</para>
    /// <para>Expected outcome: The file, or null after one console line that says the log goes to the console only. A file that cannot be deleted is skipped with one line that names the type of the failure.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder of the log files.</param>
    /// <param name="now">The time of the start.</param>
    /// <param name="processId">The process ID, which keeps two hosts that start in the same second apart.</param>
    public static HostLogFile? Open(string folder, DateTimeOffset now, int processId)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        try
        {
            Directory.CreateDirectory(folder);
            Clean(folder);
            string name = string.Create(CultureInfo.InvariantCulture, $"host-{now.UtcDateTime:yyyyMMdd-HHmmss}-{processId}.log");
            string path = System.IO.Path.Combine(folder, name);
            var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            return new HostLogFile(path, new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            GameLog.Info("The log file could not be written ({0}), so the log goes to the console only", exception.GetType().Name);
            return null;
        }
    }

    /// <summary>Appends one line.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the line and a <c>\n</c> and flushes it.</para>
    /// <para>When to use: For every line of the log.</para>
    /// <para>Expected outcome: True when the line was written. After a failed write the file is closed and every later call returns false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line, without its line end.</param>
    public bool TryWrite(string line)
    {
        lock (_lock)
        {
            if (_writer is null)
            {
                return false;
            }

            try
            {
                _writer.Write(line);
                _writer.Write('\n');
                return true;
            }
            catch (Exception exception) when (exception is IOException or ObjectDisposedException or UnauthorizedAccessException)
            {
                CloseWriter();
                return false;
            }
        }
    }

    /// <summary>Closes the file.</summary>
    public void Dispose()
    {
        lock (_lock)
        {
            _closed = true;
            CloseWriter();
        }
    }

    /// <summary>Disposes the writer and forgets it, under the lock.</summary>
    /// <remarks>
    /// <para>Purpose: A file on a full disk fails again when its writer flushes on dispose, and that failure must not reach the line's caller or the end of the program.</para>
    /// <para>When to use: After a failed write, and in <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: The writer is null, whether or not its dispose failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void CloseWriter()
    {
        try
        {
            _writer?.Dispose();
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or UnauthorizedAccessException)
        {
            // The file is already given up, and the sink says so on the console.
        }
        finally
        {
            _writer = null;
        }
    }

    /// <summary>Deletes all but the newest four files of the folder.</summary>
    /// <param name="folder">The folder.</param>
    private static void Clean(string folder)
    {
        string[] names = [.. Directory.EnumerateFiles(folder, "host-*.log").Select(System.IO.Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];
        foreach (string name in names.Take(Math.Max(0, names.Length - KeptBefore)))
        {
            try
            {
                File.Delete(System.IO.Path.Combine(folder, name));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                GameLog.Info("An old log file could not be deleted ({0})", exception.GetType().Name);
            }
        }
    }
}
