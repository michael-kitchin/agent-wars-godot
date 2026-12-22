using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the host program's log file.</summary>
/// <remarks>
/// <para>Purpose: Proves the name of the file, that the newest five stay, that other files are left alone, that a folder that cannot be made gives no file and one console line, and the bytes of what is written.</para>
/// <para>When to use: Run them after a change to <see cref="HostLogFile"/>.</para>
/// <para>Expected outcome: Each test works in a temporary folder.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class HostLogFileTests
{
    /// <summary>The time of the start in the tests.</summary>
    private static readonly DateTimeOffset Started = new(2026, 12, 21, 14, 3, 7, TimeSpan.FromHours(1));

    /// <summary>The file is named by the UTC time and the process ID.</summary>
    [Fact]
    public void TheNameHoldsTheUtcTimeAndTheProcessId()
    {
        using var folder = new TemporaryFolder();

        using HostLogFile? file = HostLogFile.Open(folder.Path, Started, 4321);

        Assert.NotNull(file);
        Assert.Equal("host-20261221-130307-4321.log", Path.GetFileName(file.Path));
        Assert.Matches(@"^host-\d{8}-\d{6}-\d+\.log$", Path.GetFileName(file.Path));
    }

    /// <summary>With six old files, the newest four stay with the new one, and other files are untouched.</summary>
    [Fact]
    public void TheNewestFiveStayAndOtherFilesAreLeftAlone()
    {
        using var folder = new TemporaryFolder();
        for (int day = 1; day <= 6; day++)
        {
            File.WriteAllText(Path.Combine(folder.Path, $"host-2026120{day}-000000-1.log"), "old");
        }

        File.WriteAllText(Path.Combine(folder.Path, "notes.txt"), "mine");
        File.WriteAllText(Path.Combine(folder.Path, "client-20261201.log"), "other");

        using HostLogFile? file = HostLogFile.Open(folder.Path, Started, 7);

        string[] logs = [.. Directory.GetFiles(folder.Path, "host-*.log").Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];
        Assert.Equal(5, logs.Length);
        Assert.Equal(["host-20261203-000000-1.log", "host-20261204-000000-1.log", "host-20261205-000000-1.log", "host-20261206-000000-1.log", "host-20261221-130307-7.log"], logs);
        Assert.True(File.Exists(Path.Combine(folder.Path, "notes.txt")));
        Assert.True(File.Exists(Path.Combine(folder.Path, "client-20261201.log")));
    }

    /// <summary>A folder that is a file gives no log file and one console line.</summary>
    [Fact]
    public void AFolderThatCannotBeMadeGivesNullAndOneLine()
    {
        using var log = new CapturedLog();
        using var folder = new TemporaryFolder();
        string blocker = Path.Combine(folder.Path, "blocker");
        File.WriteAllText(blocker, "a file");

        HostLogFile? file = HostLogFile.Open(blocker, Started, 1);

        Assert.Null(file);
        string line = Assert.Single(log.Lines);
        Assert.Equal("The log file could not be written (IOException), so the log goes to the console only", line);
    }

    /// <summary>Two lines are written with a line feed and no byte order mark, and can be read while the file is open.</summary>
    [Fact]
    public void LinesAreReadableWhileOpenWithLineFeedsAndNoByteOrderMark()
    {
        using var folder = new TemporaryFolder();
        using HostLogFile file = HostLogFile.Open(folder.Path, Started, 1)!;

        Assert.True(file.TryWrite("first é"));
        Assert.True(file.TryWrite("second"));

        byte[] bytes;
        using (var reader = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var copy = new MemoryStream())
        {
            reader.CopyTo(copy);
            bytes = copy.ToArray();
        }

        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal("first é\nsecond\n", Encoding.UTF8.GetString(bytes));
    }

    /// <summary>After the file is disposed, a write says it failed.</summary>
    [Fact]
    public void AWriteAfterTheCloseFails()
    {
        using var folder = new TemporaryFolder();
        HostLogFile file = HostLogFile.Open(folder.Path, Started, 1)!;
        file.Dispose();

        Assert.False(file.TryWrite("late"));
    }
}
