using AgentWars.Core.Logging;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Keys;
using AgentWars.Host.Tests.Keys;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks the list of hosts that the player joined lately.</summary>
/// <remarks>
/// <para>Purpose: The list holds a token that opens a seat, so it must reach the disk only encrypted, survive a damaged file, a file of another user and a cipher that throws, and never log an address, a name or a token.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class RecentGamesTests : IDisposable
{
    /// <summary>A host name that must appear nowhere on disk in plain text or in the log.</summary>
    private const string HostName = "game.example.test";

    /// <summary>A folder of its own.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The captured log.</summary>
    private readonly KeyLogSink _sink = new();

    /// <summary>Starts the capture.</summary>
    /// <remarks>
    /// <para>Purpose: The logger is shared, so these tests run one at a time.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecentGamesTests() => GameLog.Configure(LogLevel.Trace, _sink);

    /// <summary>Ends the capture and removes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves nothing behind.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is back at its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        GameLog.Configure(LogLevel.Info, null);
        _folder.Dispose();
    }

    /// <summary>An entry with a token comes back after a new start, and the file does not hold its text in plain form.</summary>
    [Fact]
    public void AnEntryWithATokenSurvivesARestartEncrypted()
    {
        var first = new RecentGames(_folder.Path, new XorKeyCipher());
        first.Remember(HostName, 47800, "Ada", Token(1));

        var second = new RecentGames(_folder.Path, new XorKeyCipher());

        RecentGame entry = Assert.Single(second.Entries);
        Assert.Equal((HostName, 47800, "Ada"), (entry.Host, entry.Port, entry.Name));
        Assert.True(entry.HasToken);
        Assert.Equal(Token(1).Token, entry.Token);
        byte[] file = File.ReadAllBytes(Path.Combine(_folder.Path, RecentGames.FileName));
        Assert.False(file.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(HostName)) >= 0);
        Assert.Empty(Directory.GetFiles(_folder.Path, "*.tmp"));
        AssertLogIsClean();
    }

    /// <summary>The newest entry is first, the same address is not listed twice and only eight are kept.</summary>
    [Fact]
    public void TheNewestIsFirstAndOnlyEightAreKept()
    {
        var games = new RecentGames(_folder.Path, new XorKeyCipher());
        for (int port = 1000; port < 1012; port++)
        {
            games.Remember("host", port, "Ada", null);
        }

        games.Remember("HOST", 1005, "Ada Two", null);

        Assert.Equal(RecentGames.MaxEntries, games.Entries.Count);
        Assert.Equal(1005, games.Entries[0].Port);
        Assert.Equal("Ada Two", games.Entries[0].Name);
        Assert.Single(games.Entries, entry => entry.Port == 1005);
        Assert.DoesNotContain(games.Entries, entry => entry.Port == 1000);
    }

    /// <summary>Forgetting a token keeps the host in the list, and removing deletes it.</summary>
    [Fact]
    public void ForgettingATokenKeepsTheHostAndRemovingDeletesIt()
    {
        var games = new RecentGames(_folder.Path, new XorKeyCipher());
        games.Remember("host", 47800, "Ada", Token(1));

        games.ForgetToken("host", 47800);
        Assert.False(new RecentGames(_folder.Path, new XorKeyCipher()).Entries.Single().HasToken);

        games.Remove("host", 47800);
        Assert.Empty(new RecentGames(_folder.Path, new XorKeyCipher()).Entries);
    }

    /// <summary>A damaged file, a file that is too big and a file of another version load as an empty list.</summary>
    /// <param name="kind">Which fault.</param>
    [Theory]
    [InlineData("garbage")]
    [InlineData("truncated")]
    [InlineData("newer")]
    [InlineData("huge")]
    public void AFileThatCannotBeReadLoadsAsEmpty(string kind)
    {
        var good = new RecentGames(_folder.Path, new XorKeyCipher());
        good.Remember("host", 47800, "Ada", Token(1));
        string path = Path.Combine(_folder.Path, RecentGames.FileName);
        byte[] bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, kind switch
        {
            "garbage" => [1, 2, 3, 4, 5, 6, 7, 8],
            "truncated" => bytes[..(bytes.Length / 2)],
            "newer" => [.. bytes[..4], 9, .. bytes[5..]],
            _ => new byte[200_000],
        });

        var again = new RecentGames(_folder.Path, new XorKeyCipher());

        Assert.Empty(again.Entries);
        AssertLogIsClean();
    }

    /// <summary>A cipher that throws, as another Windows user's data would make it, gives an empty list and a clean log.</summary>
    [Fact]
    public void AFileOfAnotherUserLoadsAsEmpty()
    {
        new RecentGames(_folder.Path, new XorKeyCipher()).Remember(HostName, 47800, "Ada", Token(1));

        var other = new RecentGames(_folder.Path, new ThrowingKeyCipher("secret reason"));

        Assert.Empty(other.Entries);
        AssertLogIsClean();
        Assert.DoesNotContain(_sink.Lines, line => line.Contains("secret reason", StringComparison.Ordinal));
    }

    /// <summary>A cipher that cannot encrypt keeps the list in memory and writes nothing.</summary>
    [Fact]
    public void ACipherThatThrowsOnSaveKeepsTheListInMemory()
    {
        var games = new RecentGames(_folder.Path, new ThrowingKeyCipher("secret reason"));

        games.Remember(HostName, 47800, "Ada", Token(1));

        Assert.Single(games.Entries);
        Assert.False(File.Exists(Path.Combine(_folder.Path, RecentGames.FileName)));
        Assert.Empty(Directory.GetFiles(_folder.Path, "*.tmp"));
        AssertLogIsClean();
    }

    /// <summary>Where nothing can be stored the list lives in memory only and never touches the disk.</summary>
    [Fact]
    public void WhereTheCipherCannotStoreTheListIsInMemoryOnly()
    {
        var games = new RecentGames(_folder.Path, new MemoryOnlyCipher());

        games.Remember("host", 47800, "Ada", Token(1));

        Assert.False(games.CanStore);
        Assert.Single(games.Entries);
        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    /// <summary>The text of an entry names no host and no token.</summary>
    [Fact]
    public void TheTextOfAnEntryHoldsNoHostAndNoToken()
    {
        var entry = new RecentGame { Host = HostName, Port = 47800, Name = "Ada", LastUsed = DateTimeOffset.UnixEpoch, RunId = Token(1).RunId, PlayerId = "p1", Token = Token(1).Token };

        string text = entry.ToString();

        Assert.DoesNotContain(HostName, text, StringComparison.Ordinal);
        Assert.DoesNotContain("Ada", text, StringComparison.Ordinal);
        Assert.Contains("HasToken = True", text, StringComparison.Ordinal);
    }

    /// <summary>The time of the last use comes from the given clock.</summary>
    [Fact]
    public void TheLastUseComesFromTheGivenClock()
    {
        var games = new RecentGames(_folder.Path, new XorKeyCipher(), new ManualTimeProvider());

        games.Remember("host", 47800, "Ada", null);

        Assert.Equal(new ManualTimeProvider().GetUtcNow(), games.Entries.Single().LastUsed);
    }

    /// <summary>Makes a token for a test.</summary>
    /// <remarks>
    /// <para>Purpose: Made-up bytes, never a real token.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A token whose bytes differ for each number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">A number that makes the bytes differ.</param>
    private static RejoinToken Token(byte number) => new([number, 2, 3, 4], "player-" + number, [.. Enumerable.Repeat(number, 32)]);

    /// <summary>Checks that the log holds no address, name or secret.</summary>
    /// <remarks>
    /// <para>Purpose: The list holds what must never be logged.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: No line holds the host, the folder or a reason a cipher gave.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    private void AssertLogIsClean() => Assert.All(_sink.Lines, line =>
    {
        Assert.DoesNotContain(HostName, line, StringComparison.Ordinal);
        Assert.DoesNotContain(_folder.Path, line, StringComparison.Ordinal);
        Assert.DoesNotContain("secret reason", line, StringComparison.Ordinal);
    });
}
