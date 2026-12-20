using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the settings file of a dedicated host.</summary>
/// <remarks>
/// <para>Purpose: Proves that the committed sample is valid, that each kind of mistake is refused with the place in the file and never repeats a value, and that a secret in the file is refused with the environment variable to use.</para>
/// <para>When to use: Run it after a change to <see cref="DedicatedSettings"/> or the options that it shares with the console.</para>
/// <para>Expected outcome: Every refusal is one sentence that names the place, and no sentence holds the value that was refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DedicatedSettingsTests
{
    /// <summary>A secret that a test puts in a file, which must never come back out.</summary>
    private const string Secret = "sk-invented-secret-value";

    /// <summary>Reads no environment variable.</summary>
    private static string? NoEnvironment(string name) => null;

    /// <summary>Wraps a list of seats in a file.</summary>
    private static string File(string seats, string extra = "") => $$"""{ "map": "western_europe", {{extra}} "seats": [{{seats}}] }""";

    /// <summary>The committed sample file of the repository.</summary>
    private static string SamplePath() => Path.GetFullPath(Path.Combine(PackFolder.Root(), "..", "..", "doc", "samples", "dedicated-host.json"));

    /// <summary>The sample file in doc/samples is valid, and its homes exist on its map.</summary>
    [Fact]
    public void TheCommittedSampleIsValid()
    {
        DedicatedSettings settings = DedicatedSettings.Read(SamplePath(), false, NoEnvironment);

        Assert.Equal("western_europe", settings.MapId);
        Assert.Equal(4, settings.Seats.Length);
        Assert.Equal("Ann", settings.Seats[0].Name);
        Assert.Equal(DoctrineChoice.Cautious, settings.Seats[2].Commander.Doctrine);
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), settings.MapId);
        settings.CheckAgainst(summary);
    }

    /// <summary>Every default of a short file is the console's default.</summary>
    [Fact]
    public void ADefaultFileHoldsTheConsolesDefaults()
    {
        DedicatedSettings settings = DedicatedSettings.Parse(File("""{ "kind": "human" }, { "kind": "ai" }"""), false, NoEnvironment);

        Assert.Equal(47800, settings.Port);
        Assert.Equal(AgentWars.Host.Transports.ListenScope.ThisComputer, settings.Listen);
        Assert.Equal(int.MaxValue, settings.Turns);
        Assert.Equal(1u, settings.Seed);
        Assert.Null(settings.Seats[1].Commander.Model);
    }

    /// <summary>A file that names the battles with humans keeps the value, and one that leaves it out lets the seats decide.</summary>
    [Fact]
    public void OnlyANamedBattlesValueIsPicked()
    {
        const string seats = """{ "kind": "human" }, { "kind": "human" }""";

        Assert.False(DedicatedSettings.Parse(File(seats), false, NoEnvironment).BattlesPicked);
        DedicatedSettings named = DedicatedSettings.Parse(File(seats, """ "battles": "off", """), false, NoEnvironment);
        Assert.True(named.BattlesPicked);
        Assert.Equal(AgentWars.Core.Battles.HumanBattles.Off, named.Battles.WithHumans);
    }

    /// <summary>Each mistake is refused with its place and with no value.</summary>
    [Theory]
    [InlineData("{ not json", "not valid JSON, near line 1")]
    [InlineData("[]", "must hold one JSON object")]
    [InlineData("""{ "map": "western_europe", "colour": "red", "seats": [] }""", "colour is not a setting")]
    [InlineData("""{ "map": "western_europe", "port": 70000, "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "port must be a whole number from 0 to 65535")]
    [InlineData("""{ "map": "nowhere", "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "map must be one of")]
    [InlineData("""{ "map": "western_europe", "listen": "everywhere", "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "listen must be this-computer or network")]
    [InlineData("""{ "map": "western_europe", "turn-timer": 7, "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "turn-timer")]
    [InlineData("""{ "map": "western_europe", "map": "global", "seats": [] }""", "map is given more than once")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }] }""", "seats must hold 2 to 6 seats")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "ai" }, { "kind": "ai" }] }""", "holds no human seat")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "robot" }, { "kind": "ai" }] }""", "seats[0].kind must be human or ai")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "human", "colour": 1 }] }""", "seats[1].colour is not a setting")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "human", "model": "a/b" }] }""", "seats[1] is a human seat")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai", "doctrine": "wild" }] }""", "seats[1].doctrine is not valid")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai", "effort": "extreme" }] }""", "seats[1].effort is not valid")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai", "name": "" }] }""", "seats[1].name must be 1 to 64 characters")]
    [InlineData("""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai", "model": "openai/gpt-4o" }] }""", "AGENT_WARS_OPENROUTER_KEY")]
    [InlineData("""{ "map": "western_europe", "standIn": { "model": "openai/gpt-4o" }, "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "AGENT_WARS_STAND_IN_KEY")]
    [InlineData("""{ "map": "western_europe", "standIn": { "effort": "low" }, "seats": [{ "kind": "human" }, { "kind": "ai" }] }""", "standIn")]
    public void AMistakeIsRefusedWithItsPlace(string text, string fragment)
    {
        FormatException refused = Assert.Throws<FormatException>(() => DedicatedSettings.Parse(text, false, NoEnvironment));

        Assert.Contains(fragment, refused.Message, StringComparison.Ordinal);
    }

    /// <summary>A name that looks like a secret is refused wherever it stands, with the variable to use, and the value never appears.</summary>
    [Theory]
    [InlineData("password", "AGENT_WARS_MATCH_PASSWORD", "AGENT_WARS_MATCH_PASSWORD")]
    [InlineData("apiKey", "AGENT_WARS_OPENROUTER_KEY", "AGENT_WARS_STAND_IN_KEY")]
    [InlineData("token", "makes its own tokens", "makes its own tokens")]
    [InlineData("key", "AGENT_WARS_OPENROUTER_KEY", "AGENT_WARS_STAND_IN_KEY")]
    public void ASecretInTheFileIsRefusedAndNeverRepeated(string name, string fragment, string standInFragment)
    {
        string top = $$"""{ "{{name}}": "{{Secret}}", "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai" }] }""";
        string seat = $$"""{ "map": "western_europe", "seats": [{ "kind": "human" }, { "kind": "ai", "{{name}}": "{{Secret}}" }] }""";
        string standIn = $$"""{ "map": "western_europe", "standIn": { "{{name}}": "{{Secret}}" }, "seats": [{ "kind": "human" }, { "kind": "ai" }] }""";

        foreach ((string text, string expected) in new[] { (top, fragment), (seat, fragment), (standIn, standInFragment) })
        {
            FormatException refused = Assert.Throws<FormatException>(() => DedicatedSettings.Parse(text, false, NoEnvironment));

            Assert.Contains(expected, refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(Secret, refused.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>The stand-in's key and a seat's key are read from the environment, so a file with models parses when the variables are set.</summary>
    [Fact]
    public void ModelsAreAcceptedWhenTheKeysAreInTheEnvironment()
    {
        string text = File("""{ "kind": "human" }, { "kind": "ai", "model": "openai/gpt-4o", "effort": "low", "sort": "price", "doctrine": "aggressive" }""", "\"standIn\": { \"model\": \"openai/gpt-4o-mini\" },");

        DedicatedSettings settings = DedicatedSettings.Parse(text, false, name => name is "AGENT_WARS_OPENROUTER_KEY" or "AGENT_WARS_STAND_IN_KEY" ? "sk-invented-key-1234" : null);

        Assert.Equal("openai/gpt-4o", settings.Seats[1].Commander.Model);
        Assert.NotNull(settings.Seats[1].Key);
        Assert.Equal(DoctrineChoice.Aggressive, settings.Seats[1].Commander.Doctrine);
        Assert.True(settings.StandIn.UsesModel);
    }

    /// <summary>A home that the map lacks, and one that two seats name, are refused with the seat.</summary>
    [Fact]
    public void AHomeThatTheMapLacksOrTwoSeatsNameIsRefused()
    {
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        DedicatedSettings missing = DedicatedSettings.Parse(File("""{ "kind": "human", "home": "atlantis" }, { "kind": "ai" }"""), false, NoEnvironment);
        DedicatedSettings twice = DedicatedSettings.Parse(File("""{ "kind": "human", "home": "southern_france" }, { "kind": "ai", "home": "southern_france" }"""), false, NoEnvironment);

        Assert.Contains("seats[0].home is not a home region", Assert.Throws<FormatException>(() => missing.CheckAgainst(summary)).Message, StringComparison.Ordinal);
        Assert.Contains("seats[1].home is taken", Assert.Throws<FormatException>(() => twice.CheckAgainst(summary)).Message, StringComparison.Ordinal);
    }

    /// <summary>A match file fixes the map, the seats and the options, so the file may not name them.</summary>
    [Theory]
    [InlineData("""{ "map": "western_europe" }""", "map cannot be set with --load")]
    [InlineData("""{ "seats": [] }""", "seats cannot be set with --load")]
    [InlineData("""{ "turn-timer": 5 }""", "turn-timer cannot be set with --load")]
    public void ALoadRefusesWhatTheMatchFileHolds(string text, string fragment)
    {
        FormatException refused = Assert.Throws<FormatException>(() => DedicatedSettings.Parse(text, true, NoEnvironment));

        Assert.Contains(fragment, refused.Message, StringComparison.Ordinal);
    }

    /// <summary>A file for a load may hold the port, the listen scope, the turns and the stand-in.</summary>
    [Fact]
    public void ALoadTakesThePortTheTurnsAndTheScope()
    {
        DedicatedSettings settings = DedicatedSettings.Parse("""{ "port": 0, "listen": "network", "turns": 3 }""", true, NoEnvironment);

        Assert.Equal(0, settings.Port);
        Assert.Equal(AgentWars.Host.Transports.ListenScope.EveryNetwork, settings.Listen);
        Assert.Equal(3, settings.Turns);
        Assert.Empty(settings.Seats);
    }

    /// <summary>A file over 256 KiB is refused before it is read, and a missing file says so without its path.</summary>
    [Fact]
    public void ATooLargeOrMissingFileIsRefusedWithoutItsPath()
    {
        using var folder = new TemporaryFolder();
        string large = Path.Combine(folder.Path, "large.json");
        System.IO.File.WriteAllText(large, new string(' ', DedicatedSettings.MaxBytes + 1));
        string missing = Path.Combine(folder.Path, "missing.json");

        FormatException tooLarge = Assert.Throws<FormatException>(() => DedicatedSettings.Read(large, false, NoEnvironment));
        FormatException absent = Assert.Throws<FormatException>(() => DedicatedSettings.Read(missing, false, NoEnvironment));

        Assert.Contains("larger than 256 KiB", tooLarge.Message, StringComparison.Ordinal);
        Assert.Contains("does not exist", absent.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(folder.Path, tooLarge.Message + absent.Message, StringComparison.Ordinal);
    }

    /// <summary>JSON that nests deeper than the limit is refused and not parsed.</summary>
    [Fact]
    public void DeepNestingIsRefused()
    {
        string text = string.Concat(Enumerable.Repeat("[", 40)) + string.Concat(Enumerable.Repeat("]", 40));

        FormatException refused = Assert.Throws<FormatException>(() => DedicatedSettings.Parse(text, false, NoEnvironment));

        Assert.Contains("not valid JSON", refused.Message, StringComparison.Ordinal);
    }
}
