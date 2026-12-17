using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Host.Keys;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Keys;

/// <summary>Checks the file that keeps the commander key.</summary>
/// <remarks>
/// <para>Purpose: The key must reach the disk only encrypted, and a bad file must load as no key without logging content.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Save and load round trip, damaged and newer files, a failing cipher, Forget and memory only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class KeyFileTests : IDisposable
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The text that must appear nowhere on disk or in the log.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real-0123456789";

    /// <summary>A folder of its own.</summary>
    /// <remarks>
    /// <para>Purpose: The file goes under the system temp folder, never in the repository.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Deleted when the test ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The captured log.</summary>
    /// <remarks>
    /// <para>Purpose: Every test ends by reading it for the key.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Holds the lines at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly KeyLogSink _sink = new();

    /// <summary>Starts the capture.</summary>
    /// <remarks>
    /// <para>Purpose: The logger is shared, so the tests run one at a time.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public KeyFileTests() => GameLog.Configure(LogLevel.Trace, _sink);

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

    /// <summary>Reads the file's bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The tests look for the key in them.</para>
    /// <para>When to use: After a save.</para>
    /// <para>Expected outcome: The bytes of the key file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private byte[] FileBytes() => File.ReadAllBytes(Path.Combine(_folder.Path, KeyFile.FileName));

    /// <summary>Checks that no log line holds the key, the folder or the cipher's message.</summary>
    /// <remarks>
    /// <para>Purpose: The one check that ends each test.</para>
    /// <para>When to use: At the end of a test.</para>
    /// <para>Expected outcome: The assertion passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void AssertLogIsClean()
    {
        Assert.All(_sink.Lines, line =>
        {
            Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal);
            Assert.DoesNotContain(_folder.Path, line, StringComparison.Ordinal);
            Assert.DoesNotContain("secret reason", line, StringComparison.Ordinal);
        });
    }

    /// <summary>A key survives a save and a load, and the file does not hold it.</summary>
    /// <remarks>
    /// <para>Purpose: The key must reach the disk only encrypted.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The loaded key equals the saved one, and its bytes are in the file in neither ASCII nor UTF-16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASavedKeyLoadsAgainAndIsNotInTheFile()
    {
        var file = new KeyFile(_folder.Path, new XorKeyCipher());
        Assert.True(file.Save(new ApiKey(FakeKey)));
        Assert.Equal(new ApiKey(FakeKey), file.Load());
        byte[] bytes = FileBytes();
        Assert.Equal("AWKY", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.Equal(1, bytes[4]);
        Assert.False(bytes.AsSpan().IndexOf(System.Text.Encoding.ASCII.GetBytes(FakeKey)) >= 0);
        Assert.False(bytes.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes(FakeKey)) >= 0);
        Assert.Empty(Directory.GetFiles(_folder.Path, "*.tmp"));
        AssertLogIsClean();
    }

    /// <summary>A second save replaces the first key.</summary>
    /// <remarks>
    /// <para>Purpose: The new key must win, with no temporary file left.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The second key loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASaveReplacesTheOldFile()
    {
        var file = new KeyFile(_folder.Path, new XorKeyCipher());
        Assert.True(file.Save(new ApiKey(FakeKey)));
        Assert.True(file.Save(new ApiKey(FakeKey + "-two")));
        Assert.Equal(new ApiKey(FakeKey + "-two"), file.Load());
        Assert.Empty(Directory.GetFiles(_folder.Path, "*.tmp"));
    }

    /// <summary>With no file there is no key.</summary>
    /// <remarks>
    /// <para>Purpose: A first run has nothing to read.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Null, and nothing logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingFileLoadsAsNoKey()
    {
        Assert.Null(new KeyFile(_folder.Path, new XorKeyCipher()).Load());
        AssertLogIsClean();
    }

    /// <summary>A damaged file is no key.</summary>
    /// <remarks>
    /// <para>Purpose: A crash or an edit must not stop the client.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Null for a wrong mark, for a cut file and for bytes the cipher cannot read, each with one line and no content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADamagedFileLoadsAsNoKeyAndLogsOneLine()
    {
        var file = new KeyFile(_folder.Path, new XorKeyCipher());
        string path = Path.Combine(_folder.Path, KeyFile.FileName);
        File.WriteAllBytes(path, [1, 2, 3, 4, 5, 6, 7]);
        Assert.Null(file.Load());
        File.WriteAllBytes(path, [(byte)'A', (byte)'W', (byte)'K', (byte)'Y', 1]);
        Assert.Null(file.Load());
        Assert.True(file.Save(new ApiKey(FakeKey)));
        byte[] good = File.ReadAllBytes(path);
        Assert.Null(new KeyFile(_folder.Path, new ThrowingKeyCipher("secret reason")).Load());
        Assert.NotEmpty(_sink.Lines);
        Assert.All(_sink.Lines, line => Assert.Contains("key", line, StringComparison.OrdinalIgnoreCase));
        AssertLogIsClean();
    }

    /// <summary>A file with a newer version byte is not read.</summary>
    /// <remarks>
    /// <para>Purpose: A later program may write another layout.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewerVersionLoadsAsNoKey()
    {
        var file = new KeyFile(_folder.Path, new XorKeyCipher());
        Assert.True(file.Save(new ApiKey(FakeKey)));
        byte[] bytes = FileBytes();
        bytes[4] = 2;
        File.WriteAllBytes(Path.Combine(_folder.Path, KeyFile.FileName), bytes);
        Assert.Null(file.Load());
        AssertLogIsClean();
    }

    /// <summary>When encrypting fails the key is not saved.</summary>
    /// <remarks>
    /// <para>Purpose: The key stays in memory, and the log says only that it was not saved.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: False, no file, and a line without the exception message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailingCipherSavesNothingAndLogsNoMessage()
    {
        var file = new KeyFile(_folder.Path, new ThrowingKeyCipher("secret reason"));
        Assert.False(file.Save(new ApiKey(FakeKey)));
        Assert.False(File.Exists(Path.Combine(_folder.Path, KeyFile.FileName)));
        Assert.Contains(_sink.Lines, line => line.Contains("not saved", StringComparison.Ordinal));
        AssertLogIsClean();
    }

    /// <summary>Forget deletes the file and any temporary one.</summary>
    /// <remarks>
    /// <para>Purpose: A player who clears the key removes it from the disk.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No file, and Load gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ForgetRemovesTheFile()
    {
        var file = new KeyFile(_folder.Path, new XorKeyCipher());
        Assert.True(file.Save(new ApiKey(FakeKey)));
        File.WriteAllBytes(Path.Combine(_folder.Path, KeyFile.FileName + ".tmp"), [1]);
        file.Forget();
        Assert.Empty(Directory.GetFiles(_folder.Path));
        Assert.Null(file.Load());
        file.Forget();
    }

    /// <summary>A system with no cipher saves nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Linux and macOS keep the key in memory only.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: CanStore is false, Save returns false and writes no file, and Load gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MemoryOnlyKeepsNothing()
    {
        var file = new KeyFile(_folder.Path, new MemoryOnlyCipher());
        Assert.False(file.CanStore);
        Assert.False(file.Save(new ApiKey(FakeKey)));
        Assert.Empty(Directory.GetFiles(_folder.Path));
        Assert.Null(file.Load());
    }

    /// <summary>The real cipher saves and loads on Windows.</summary>
    /// <remarks>
    /// <para>Purpose: Windows data protection must keep the bytes from the file.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The key loads again, and its UTF-8 and UTF-16 bytes are not in the file. On other systems the test is skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowsCipherRoundTripsAndHidesTheKey()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows data protection is only on Windows.");
        var file = new KeyFile(_folder.Path, new WindowsKeyCipher());
        Assert.True(file.CanStore);
        Assert.True(file.Save(new ApiKey(FakeKey)));
        Assert.Equal(new ApiKey(FakeKey), file.Load());
        byte[] bytes = FileBytes();
        Assert.False(bytes.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(FakeKey)) >= 0);
        Assert.False(bytes.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes(FakeKey)) >= 0);
        AssertLogIsClean();
    }

    /// <summary>The system chooses the right cipher.</summary>
    /// <remarks>
    /// <para>Purpose: Only Windows keeps a key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: CanStore is true on Windows and false elsewhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSystemsOwnCipherMatchesThePlatform()
    {
        Assert.Equal(OperatingSystem.IsWindows(), KeyFile.ChooseCipher().CanStore);
        Assert.Equal(OperatingSystem.IsWindows(), new KeyFile(_folder.Path).CanStore);
    }

    /// <summary>The system's own cipher keeps a key only where it can encrypt one.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what a player gets on each platform, on a folder that does not exist yet.</para>
    /// <para>When to use: Runs with the host tests, on Windows and Linux.</para>
    /// <para>Expected outcome: On Windows the key is saved and loads again. Elsewhere Save returns false and no file appears.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSystemsOwnCipherKeepsAKeyOnlyWhereItCanEncryptOne()
    {
        string folder = Path.Combine(_folder.Path, "profile", "keys");
        var file = new KeyFile(folder);
        bool saved = file.Save(new ApiKey(FakeKey));
        if (OperatingSystem.IsWindows())
        {
            Assert.True(saved);
            Assert.True(File.Exists(Path.Combine(folder, KeyFile.FileName)));
            Assert.Equal(new ApiKey(FakeKey), file.Load());
        }
        else
        {
            Assert.False(saved);
            Assert.Empty(Directory.GetFiles(_folder.Path, "*", SearchOption.AllDirectories));
            Assert.Null(file.Load());
        }

        AssertLogIsClean();
    }

    /// <summary>A folder that cannot be written keeps no key and throws nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A locked-down profile must not stop the client.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Save returns false and Load returns null. The one log line holds neither the folder nor the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFolderThatCannotBeWrittenKeepsNoKeyAndThrowsNothing()
    {
        string blocker = Path.Combine(_folder.Path, "blocker");
        File.WriteAllBytes(blocker, [1]);
        var file = new KeyFile(Path.Combine(blocker, "keys"), new XorKeyCipher());
        Assert.False(file.Save(new ApiKey(FakeKey)));
        Assert.Null(file.Load());
        Assert.Single(_sink.Lines);
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(blocker, line, StringComparison.Ordinal));
        AssertLogIsClean();
    }

    /// <summary>A fresh profile logs nothing, and the first save makes the folder.</summary>
    /// <remarks>
    /// <para>Purpose: A first start must leave a quiet log, with no keys folder yet.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Load gives null with no line, and Save then creates the folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFreshFolderLogsNothingAndTheFirstSaveCreatesIt()
    {
        string folder = Path.Combine(_folder.Path, "fresh", "keys");
        var file = new KeyFile(folder, new XorKeyCipher());
        Assert.Null(file.Load());
        Assert.Empty(_sink.Lines);
        Assert.False(Directory.Exists(folder));
        Assert.True(file.Save(new ApiKey(FakeKey)));
        Assert.True(Directory.Exists(folder));
        AssertLogIsClean();
    }
}
