using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the sink of the host program's log.</summary>
/// <remarks>
/// <para>Purpose: Proves that each line gets a time and loses the home folder on the console and in the file, and that a file that stops working leaves the console going.</para>
/// <para>When to use: Run them after a change to <see cref="HostLogSink"/>.</para>
/// <para>Expected outcome: The console is a stand-in that keeps its lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostLogSinkTests
{
    /// <summary>A made-up home folder.</summary>
    private const string Home = "C:\\Users\\Alex Doe";

    /// <summary>A line with the home folder is written with a tilde to both outputs, after a time.</summary>
    [Fact]
    public void ALineLosesTheHomeFolderAndGainsATimeOnBothOutputs()
    {
        using var folder = new TemporaryFolder();
        var console = new Lines();
        using HostLogFile file = HostLogFile.Open(folder.Path, DateTimeOffset.Now, 1)!;
        var sink = new HostLogSink(console, file, Home, ignoreCase: true);

        sink.Write(LogLevel.Info, "Saved to C:\\Users\\Alex Doe\\AgentWars\\matches\\a.sqlite");

        string expected = "~\\AgentWars\\matches\\a.sqlite";
        string shown = Assert.Single(console.Written);
        Assert.Matches(@"^\d\d:\d\d:\d\d\.\d{3} Saved to ", shown);
        Assert.EndsWith(expected, shown, StringComparison.Ordinal);
        Assert.DoesNotContain("Alex", shown, StringComparison.Ordinal);
        using var reader = new StreamReader(new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        Assert.Equal(shown + "\n", reader.ReadToEnd());
    }

    /// <summary>A file that fails is left out with one line on the console, and the console goes on.</summary>
    [Fact]
    public void AFileThatFailsLeavesTheConsoleGoing()
    {
        using var folder = new TemporaryFolder();
        var console = new Lines();
        using HostLogFile file = HostLogFile.Wrap(folder.Path, new StreamWriter(new FailingStream(), new UTF8Encoding(false)) { AutoFlush = true });
        var sink = new HostLogSink(console, file, null, ignoreCase: false);

        sink.Write(LogLevel.Info, "one");
        sink.Write(LogLevel.Info, "two");

        Assert.Equal(3, console.Written.Count);
        Assert.EndsWith("one", console.Written[0], StringComparison.Ordinal);
        Assert.EndsWith("The log file could not be written, so the log goes to the console only", console.Written[1], StringComparison.Ordinal);
        Assert.EndsWith("two", console.Written[2], StringComparison.Ordinal);
    }

    /// <summary>A file that the program closed on purpose gives no failure line, so a late line from another thread does not mislead.</summary>
    [Fact]
    public void ALateLineAfterAnOrderlyCloseGivesNoFailureLine()
    {
        using var folder = new TemporaryFolder();
        var console = new Lines();
        HostLogFile file = HostLogFile.Open(folder.Path, DateTimeOffset.Now, 1)!;
        var sink = new HostLogSink(console, file, null, ignoreCase: false);
        file.Dispose();

        sink.Write(LogLevel.Info, "late");

        Assert.EndsWith("late", Assert.Single(console.Written), StringComparison.Ordinal);
    }

    /// <summary>A stream whose every write fails, and every flush after a write, as a full disk does.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a log file fail without a real disk problem, also when its writer flushes again as it is disposed.</para>
    /// <para>When to use: Under a writer that is passed to <see cref="HostLogFile.Wrap"/>.</para>
    /// <para>Expected outcome: Writes throw an <see cref="IOException"/>, and so does every flush once a write was tried.</para>
    /// <para>Exceptions: None of its own.</para>
    /// </remarks>
    private sealed class FailingStream : Stream
    {
        /// <summary>Whether a write was tried, after which a flush fails too.</summary>
        private bool _tried;

        /// <inheritdoc />
        public override bool CanRead => false;

        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        public override bool CanWrite => true;

        /// <inheritdoc />
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override void Flush()
        {
            if (_tried)
            {
                throw new IOException("The disk is full.");
            }
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count)
        {
            _tried = true;
            throw new IOException("The disk is full.");
        }
    }

    /// <summary>A console stand-in that keeps its lines.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the sink wrote to the console without redirecting it.</para>
    /// <para>When to use: Pass it as the sink's console part.</para>
    /// <para>Expected outcome: Every line in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Lines : ILogSink
    {
        /// <summary>The lines written.</summary>
        public List<string> Written { get; } = [];

        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => Written.Add(line);
    }
}
