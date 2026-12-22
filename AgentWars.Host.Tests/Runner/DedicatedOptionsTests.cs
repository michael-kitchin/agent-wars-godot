using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the command line of the dedicated mode.</summary>
/// <remarks>
/// <para>Purpose: Proves that the mode needs its settings file, takes only its own options, reads the password from the environment only, and reports every bad value as a format error, which the program answers with exit code 2.</para>
/// <para>When to use: Run it after a change to <see cref="DedicatedOptions"/> or to the command line parser.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DedicatedOptionsTests
{
    /// <summary>Reads no environment variable.</summary>
    private static string? NoEnvironment(string name) => null;

    /// <summary>The sample file of the repository.</summary>
    private static string Sample() => Path.GetFullPath(Path.Combine(PackFolder.Root(), "..", "..", "doc", "samples", "dedicated-host.json"));

    /// <summary>The mode, the file, the folders and the log level are read, and the match options come from the file.</summary>
    [Fact]
    public void TheModeReadsItsFileAndItsFolders()
    {
        RunnerOptions options = RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--data", "packs", "--matches", "saved", "--log-level", "debug"], NoEnvironment);

        Assert.Equal(RunnerMode.Dedicated, options.Mode);
        Assert.Equal("western_europe", options.MapId);
        Assert.Equal(4, options.Seats.Length);
        Assert.Equal("packs", options.DataFolder);
        Assert.Equal("saved", options.MatchesFolder);
        Assert.Equal(AgentWars.Core.Logging.LogLevel.Debug, options.LogLevel);
        Assert.Null(options.Load);
        Assert.NotNull(options.Dedicated);
    }

    /// <summary>The logs folder is read, refused twice and refused without a value.</summary>
    [Fact]
    public void TheLogsFolderIsRead()
    {
        Assert.Equal("logs", RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--logs", "logs"], NoEnvironment).LogsFolder);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--logs", "a", "--logs", "b"], NoEnvironment));
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--logs"], NoEnvironment));
    }

    /// <summary>The password comes only from the environment, and its absence is no error.</summary>
    [Fact]
    public void ThePasswordComesFromTheEnvironmentOnly()
    {
        RunnerOptions with = RunnerOptions.Parse(["dedicated", "--settings", Sample()], name => name == NetworkOptions.PasswordVariable ? "an invented long password" : null);
        RunnerOptions without = RunnerOptions.Parse(["dedicated", "--settings", Sample()], NoEnvironment);

        Assert.Equal("an invented long password", with.Dedicated!.Password);
        Assert.Null(without.Dedicated!.Password);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--password", "x"], NoEnvironment));
    }

    /// <summary>A load is passed on, and the file then may not hold the seats.</summary>
    [Fact]
    public void ALoadIsPassedOn()
    {
        using var folder = new TemporaryFolder();
        string file = Path.Combine(folder.Path, "load.json");
        File.WriteAllText(file, """{ "port": 0 }""");

        RunnerOptions options = RunnerOptions.Parse(["dedicated", "--settings", file, "--load", "match.sqlite"], NoEnvironment);

        Assert.Equal("match.sqlite", options.Load!.File);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["dedicated", "--settings", Sample(), "--load", "match.sqlite"], NoEnvironment));
    }

    /// <summary>Each bad command line is a format error.</summary>
    [Theory]
    [InlineData("dedicated")]
    [InlineData("dedicated --seats human,ai")]
    [InlineData("dedicated --settings")]
    [InlineData("dedicated --settings a.json --settings b.json")]
    [InlineData("dedicated --settings missing-file.json")]
    public void ABadCommandLineIsAFormatError(string line)
    {
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(line.Split(' '), NoEnvironment));
    }

    /// <summary>The usage text names the mode and the variables, and no other mode takes its options.</summary>
    [Fact]
    public void TheUsageTextNamesTheMode()
    {
        Assert.Contains("dedicated --settings <file.json>", RunnerOptions.UsageText, StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--settings", "a.json"], NoEnvironment));
    }

    /// <summary>A home that the map lacks passes the file's own checks and is refused at startup, with the place, which ends the program with code 2.</summary>
    [Fact]
    public void AnUnknownHomeIsRefusedAtStartup()
    {
        using var folder = new TemporaryFolder();
        string file = Path.Combine(folder.Path, "homes.json");
        File.WriteAllText(file, """{ "map": "western_europe", "seats": [{ "kind": "human", "home": "atlantis" }, { "kind": "ai" }] }""");
        RunnerOptions options = RunnerOptions.Parse(["dedicated", "--settings", file, "--data", PackFolder.Root()], NoEnvironment);

        FormatException refused = Assert.Throws<FormatException>(() => PackFolders.Check(options));

        Assert.Contains("seats[0].home", refused.Message, StringComparison.Ordinal);
    }
}
