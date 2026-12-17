using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Host.Runner;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks that a match opens with the settings it is asked for, and refuses the ones it is not offered.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen chooses the size, the victory rule, the fog and the bonuses, and the host must carry them into the state, the views and the file.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The defaults open the match the host always opened, each option reaches the state, and each bad value is refused by name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchOpeningTests
{
    /// <summary>The map that the tests open matches on.</summary>
    private static readonly Lazy<GameMap> Map = new(() => GameMapLoader.Load(PackFolder.Root(), "western_europe"));

    /// <summary>Two AI seats.</summary>
    private static readonly ImmutableArray<SeatRequest> Seats = [new(SeatKind.Ai), new(SeatKind.Ai)];

    /// <summary>Opens a match with some settings.</summary>
    /// <remarks>
    /// <para>Purpose: Every test opens one the same way.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> for a setting that is not offered.</para>
    /// </remarks>
    /// <param name="settings">The settings.</param>
    private static MatchState Open(MatchSettings settings) =>
        HostedMatch.Create(Map.Value, new MatchOpening(Seats, settings, 1), new SeededRandomSources()).State;

    /// <summary>The default settings give the opening state that the older constructor gives.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may change for the console program and the tests that choose nothing.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The states have no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultSettingsOpenTheMatchTheHostAlwaysOpened()
    {
        MatchState chosen = Open(MatchOpening.DefaultSettings);
        MatchState today = new HostedMatch(Map.Value, Seats, 1, new SeededRandomSources()).State;
        Assert.Null(StateWalker.FirstDifference(today, chosen));
    }

    /// <summary>The same seed and settings give an equal opening.</summary>
    /// <remarks>
    /// <para>Purpose: A chosen match must replay.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The two states have no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSameSeedAndSettingsGiveTheSameMatch()
    {
        MatchSettings settings = MatchOpening.DefaultSettings with { Size = GameSize.Large, FogOfWar = false };
        Assert.Null(StateWalker.FirstDifference(Open(settings), Open(settings)));
    }

    /// <summary>Each chosen option is in the state and in the seat's view.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen's choices must take effect.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The state and the view carry the size, the rule, the limit, the fog and the bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOptionReachesTheStateAndTheView()
    {
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 30), false)
        {
            Bonuses = new MatchBonuses(BonusLevel.High, BonusLevel.Off, BonusLevel.Low, BonusLevel.High, 7),
            Battles = new BattleSettings(AiOnlyBattles.Unbalanced, 40, HumanBattles.Every),
        };
        MatchState state = Open(settings);
        Assert.Equal(settings, state.Settings with { Diplomacy = settings.Diplomacy });
        var match = HostedMatch.Create(Map.Value, new MatchOpening(Seats, settings, 1), new SeededRandomSources());
        Assert.Equal(settings, match.ViewFor(new SeatId(1)).Settings with { Diplomacy = settings.Diplomacy });
    }

    /// <summary>A chosen size sets the caps of the match and leaves the opening units alone.</summary>
    /// <remarks>
    /// <para>Purpose: The rules give each seat the same few opening units on every size, and the size scales the caps that later hires and builds respect.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The state names the chosen size, its caps are the size's, and the unit count is the same for Small and Large.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChosenSizeSetsTheCapsAndNotTheOpeningUnits()
    {
        MatchState small = Open(MatchOpening.DefaultSettings with { Size = GameSize.Small });
        MatchState large = Open(MatchOpening.DefaultSettings with { Size = GameSize.Large });
        Assert.Equal(GameSize.Large, large.Settings.Size);
        Assert.Equal(3 * UnitCaps.ForSize(GameSize.Small).Infantry, UnitCaps.ForSize(large.Settings.Size).Infantry);
        Assert.Equal(small.Units.Length, large.Units.Length);
    }

    /// <summary>A setting that is not offered is refused, naming the option and not the value.</summary>
    /// <remarks>
    /// <para>Purpose: The refusal must not echo what was typed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each bad value throws an ArgumentException with the option's name and without the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachBadValueIsRefusedByNameAndNeverByValue()
    {
        MatchSettings good = MatchOpening.DefaultSettings;
        (MatchSettings Bad, string Option, string Value)[] cases =
        [
            (good with { Size = (GameSize)77 }, "game size", "77"),
            (good with { Victory = new VictorySettings((VictoryRule)91, null) }, "victory rule", "91"),
            (good with { Victory = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 33) }, "turn limit", "33"),
            (good with { Bonuses = good.Bonuses with { StartMonth = 13 } }, "starting month", "13"),
            (good with { Bonuses = good.Bonuses with { StartMonth = 0 } }, "starting month", "0"),
            (good with { Bonuses = good.Bonuses with { Weather = (BonusLevel)58 } }, "weather bonus", "58"),
            (good with { Battles = good.Battles with { AiOnly = (AiOnlyBattles)44 } }, "AI-only battles", "44"),
            (good with { Battles = good.Battles with { BeatLimit = 35 } }, "AI-only beat limit", "35"),
            (good with { Battles = good.Battles with { WithHumans = (HumanBattles)62 } }, "human battles", "62"),
        ];
        foreach ((MatchSettings bad, string option, string value) in cases)
        {
            ArgumentException refused = Assert.Throws<ArgumentException>(() => Open(bad));
            Assert.Contains(option, refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(value, refused.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>A local match started with settings writes them to its file.</summary>
    /// <remarks>
    /// <para>Purpose: The file must read back with the settings the match was started with.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The file's state holds the same size, rule, fog and bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALocalMatchWritesTheChosenSettingsToItsFile()
    {
        using var folder = new TemporaryFolder();
        var settings = new MatchSettings(GameSize.Large, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 20), false)
        {
            Bonuses = MatchBonuses.Off with { StartMonth = 4 },
        };
        await using (LocalMatch match = await LocalMatch.StartAsync(new LocalMatchRequest(Seats, 1, folder.Path) { Settings = settings }, Map.Value, TestContext.Current.CancellationToken))
        {
            await match.Client.DisposeAsync();
        }

        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        MatchState read = MatchStateReader.Read(file, Map.Value);
        Assert.Equal(settings.Size, read.Settings.Size);
        Assert.Equal(settings.Victory, read.Settings.Victory);
        Assert.Equal(settings.FogOfWar, read.Settings.FogOfWar);
        Assert.Equal(settings.Bonuses, read.Settings.Bonuses);
    }
}
