using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>What a party, a watcher and a seat with no sight of the hex are shown of a battle.</summary>
/// <remarks>
/// <para>Purpose: Pins the header, the banner and the paused sentence for each role.</para>
/// <para>When to use: Runs with the Presentation tests.</para>
/// <para>Expected outcome: Every role gets its own words and controls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleWatchTests
{
    private readonly MapFixture _maps;

    public BattleWatchTests(MapFixture maps) => _maps = maps;

    private static MatchView Humans(GameMap map, bool battle, bool sees)
    {
        MatchView world = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Human, SeatKind.Human), 1);
        return battle ? world with { ActiveBattle = new ActiveBattle(BattleSamples.Lead, BattleSamples.Opposing, sees ? BattleSamples.Hex : null) } : world;
    }

    [Fact]
    public void AWatcherReadsTheTagTheWayBackAndTheNote()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = Humans(map, false, true);
        BattleHeaderInput input = BattleHeaderFacts.Of(map, world, BattleSamples.View(2), new BattleMoment(false, 2, Watching: true));

        BattleHeaderModel watcher = BattleHeaderModel.Create(input);
        BattleHeaderModel party = BattleHeaderModel.Create(BattleHeaderFacts.Of(map, world, BattleSamples.View(2), new BattleMoment(false, 2), new SeatId(1)));

        Assert.Equal(("Watching", "World map (view only)", BattleWatchText.Note), (watcher.WatchTag, watcher.ExitLabel, watcher.Note));
        Assert.Equal((null, "Exit Battle", null), (party.WatchTag, party.ExitLabel, party.Note));
    }

    [Fact]
    public void TwoPeopleFightUnderTheLimitBetweenHumansAndNoQuietBeatEndsIt()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = Humans(map, false, true);
        MatchView limited = world with { Settings = world.Settings with { Battles = world.Settings.Battles with { HumanBeatLimit = 20, BeatLimit = 30 } } };
        BattleView view = BattleSamples.View(18) with { QuietBeatStreak = 2 };

        BattleHeaderInput input = BattleHeaderFacts.Of(map, limited, view, new BattleMoment(false, 18), new SeatId(1));
        BattleHeaderModel model = BattleHeaderModel.Create(input);

        Assert.True(input.BetweenHumans);
        Assert.False(input.AiOnly);
        Assert.Equal(20, input.BeatLimit);
        Assert.Equal(" (2 left)", model.BeatsLeft);
        Assert.DoesNotContain("quiet", model.Status, StringComparison.Ordinal);
    }

    [Fact]
    public void ABattleWithNoLimitBetweenHumansShowsNoCount()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = Humans(map, false, true);
        MatchView free = world with { Settings = world.Settings with { Battles = world.Settings.Battles with { HumanBeatLimit = null } } };

        BattleHeaderModel model = BattleHeaderModel.Create(BattleHeaderFacts.Of(map, free, BattleSamples.View(4), new BattleMoment(false, 4), new SeatId(1)));

        Assert.Null(model.BeatsLeft);
    }

    [Theory]
    [InlineData(1, false, false)]
    [InlineData(2, false, false)]
    [InlineData(3, false, true)]
    public void OnlyASeatThatIsNotAPartyIsToldAndOnlyWithSightMayWatch(int seat, bool onScreen, bool sees)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = Humans(map, true, sees);

        BannerBattleInput? banner = BattleBannerFacts.Of(map, world, new SeatId(seat), onScreen, "Europe");

        Assert.Equal(seat == 3, banner is not null);
        if (banner is not null)
        {
            Assert.Equal(2, banner.Sides.Length);
            Assert.Equal(sees, banner.CanWatch);
            Assert.Equal("Europe", banner.Continent);
        }
    }

    [Fact]
    public void ASeatWithNoSightIsToldButCannotWatch()
    {
        GameMap map = _maps.Map("western_europe");
        BannerBattleInput banner = BattleBannerFacts.Of(map, Humans(map, true, false), new SeatId(3), false, null)!;

        Assert.False(banner.CanWatch);
        Assert.False(BattleBannerText.Of(banner).ShowWatch);
    }

    [Fact]
    public void NobodyIsToldWhenNoBattleIsOnWhenTheBattleIsOnScreenOrForAnObserver()
    {
        GameMap map = _maps.Map("western_europe");

        Assert.Null(BattleBannerFacts.Of(map, Humans(map, false, true), new SeatId(3), false, null));
        Assert.Null(BattleBannerFacts.Of(map, Humans(map, true, true), new SeatId(3), true, null));
        Assert.Null(BattleBannerFacts.Of(map, Humans(map, true, true), null, false, null));
    }

    [Fact]
    public void APausedBattleNamesWhomItWaitsFor()
    {
        Assert.Equal("The battle is paused until Halyard is back.", BattleWatchText.Paused(["Halyard"]));
        Assert.Equal("The battle is paused until Halyard and Corsair are back.", BattleWatchText.Paused(["Halyard", "Corsair"]));
        Assert.Equal("The battle is paused until its players are back.", BattleWatchText.Paused([]));
    }
}
