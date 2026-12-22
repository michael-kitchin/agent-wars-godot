using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Plays a console match with options for several humans, stops it, and loads it again.</summary>
/// <remarks>
/// <para>Purpose: Proves that a real <c>--load</c> run keeps the options of several humans and the beat limit between humans that the file holds, and does not replace them with the defaults of the command line.</para>
/// <para>When to use: Run it after a change to the console's load or to how those options are stored.</para>
/// <para>Expected outcome: Each test passes. No model is called.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
[Collection("SharedLogger")]
public sealed class LoadKeepsHumanOptionsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Options that differ from every default in each of the five values.</summary>
    private static readonly HumanSettings Chosen = new(5, PlayerDrops.AskHost, PauseOnDisconnect.AllHumanOnly, KnockedOutSee.EverySide);

    /// <summary>Makes the options of a new console match of one human and two AI seats with the chosen options.</summary>
    private static RunnerOptions New(string folder) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [SeatKind.Human, SeatKind.Ai, SeatKind.Ai],
        Turns = 1,
        Seed = 1,
        MapId = "western_europe",
        MatchesFolder = folder,
        LogLevel = LogLevel.Info,
        Battles = BattleSettings.Off with { HumanBeatLimit = 20 },
        Humans = Chosen,
    };

    /// <summary>Makes the options that load the only match of a folder for one more turn.</summary>
    private static RunnerOptions Load(string folder) => new()
    {
        Mode = RunnerMode.Local,
        Seats = [],
        Turns = 1,
        Seed = 1,
        MatchesFolder = folder,
        LogLevel = LogLevel.Info,
        Load = new LoadOptions(Directory.GetFiles(folder, "*.sqlite").Single(), [], [], ImmutableDictionary<string, string>.Empty),
    };

    /// <summary>Plays a match with the chosen options, loads it, and reads the file's settings.</summary>
    private async Task<MatchSettings> LoadedSettingsAsync()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(New(folder.Path), TestContext.Current.CancellationToken);
        await MatchRunner.RunAsync(Load(folder.Path), TestContext.Current.CancellationToken);
        return MatchStateReader.Read(Directory.GetFiles(folder.Path, "*.sqlite").Single(), maps.Map).Settings;
    }

    /// <summary>The beat limit between humans survives a console load.</summary>
    [Fact]
    public async Task TheBeatLimitBetweenHumansSurvivesALoad() =>
        Assert.Equal(20, (await LoadedSettingsAsync()).Battles.HumanBeatLimit);

    /// <summary>The four other options survive a console load.</summary>
    [Fact]
    public async Task TheOptionsOfSeveralHumansSurviveALoad() =>
        Assert.Equal(Chosen, (await LoadedSettingsAsync()).Humans);
}
