using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the facts that the battle header takes from the newest world view and the battle on screen.</summary>
/// <remarks>
/// <para>Purpose: The counts, the beat, the limit, the weather and the party kinds come from the right places, and nothing is kept from the opening.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleHeaderFactsTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Makes the tests with the loaded maps.</summary>
    /// <param name="maps">The loaded maps.</param>
    public BattleHeaderFactsTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a world view of an all-AI match.</summary>
    /// <param name="map">The map.</param>
    private static MatchView World(GameMap map) => OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai), 1);

    /// <summary>Makes a battle view whose units are listed by owner.</summary>
    /// <param name="hex">The battle's hex.</param>
    /// <param name="lead">The lead party's number of sub-units.</param>
    /// <param name="opposing">The opposing party's number of sub-units.</param>
    private static BattleView Battle(HexCell hex, int lead, int opposing)
    {
        BattleView sample = BattleSamples.View(3);
        BattleUnitView Row(Owner owner, int ordinal) => new($"{(owner == BattleSamples.Lead ? 1 : 2)}-{ordinal}", owner, UnitType.Infantry, hex);
        return sample with { Hex = hex, QuietBeatStreak = 2, Units = [.. Enumerable.Range(0, lead).Select(i => Row(BattleSamples.Lead, i)), .. Enumerable.Range(0, opposing).Select(i => Row(BattleSamples.Opposing, i))] };
    }

    /// <summary>The counts and the beat come from the battle on screen and the moment.</summary>
    /// <remarks>
    /// <para>Purpose: The beat is the moment's, because a playback already names the next one, and the counts are those of the view that is on screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The given numbers and an AI-only battle with the match's limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCountsAndTheBeatComeFromTheBattleAndTheMoment()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = World(map);
        BattleView view = Battle(BattleSamples.Hex, 3, 1);

        BattleHeaderInput input = BattleHeaderFacts.Of(map, world, view, new BattleMoment(true, 4));

        Assert.Equal((4, true, true, 2, 3, 1), (input.Beat, input.Playing, input.AiOnly, input.QuietStreak, input.LeadCount, input.OpposingCount));
        Assert.Equal(world.Settings.Battles.BeatLimit, input.BeatLimit);
        Assert.Equal((BattleSamples.Lead, BattleSamples.Opposing), (input.Lead, input.Opposing));
        Assert.Equal(HexCodes.For(map)[BattleSamples.Hex], input.Code);
        Assert.Equal($"Battle at ({input.Code})", BattleHeaderModel.Create(input).Title);
    }

    /// <summary>A Neutral garrison and a battle with a human change the facts.</summary>
    /// <remarks>
    /// <para>Purpose: The garrison note shows for a Neutral opposing party, which still counts its beats as the reference's battle with a lead party does, and a battle with a human counts neither beats nor quiet beats.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The garrison battle is AI-only with its note, and the battle with a human is neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralGarrisonAndAHumanPartyChangeTheFacts()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = World(map);
        BattleView garrison = Battle(BattleSamples.Hex, 2, 2) with { Opposing = Owner.Neutral };

        BattleHeaderInput neutral = BattleHeaderFacts.Of(map, world, garrison, new BattleMoment(false, 3));
        BattleHeaderInput human = BattleHeaderFacts.Of(map, world, Battle(BattleSamples.Hex, 2, 2) with { Shape = BattleShape.WithHuman }, new BattleMoment(false, 3));

        Assert.True(neutral.GarrisonDefends);
        Assert.True(neutral.AiOnly);
        Assert.False(human.AiOnly);
        Assert.Equal(0, human.QuietStreak);
        Assert.False(human.GarrisonDefends);
    }

    /// <summary>The weather is left out when its bonus is off.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the weather only while the bonus is on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A word and an icon while it is on, and neither while it is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWeatherFollowsItsBonus()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = World(map);
        world = world with { Settings = world.Settings with { Bonuses = world.Settings.Bonuses with { Weather = BonusLevel.Low } } };
        MatchView off = world with { Settings = world.Settings with { Bonuses = world.Settings.Bonuses with { Weather = BonusLevel.Off } } };
        BattleView view = Battle(BattleSamples.Hex, 1, 1);
        BattleMoment moment = new(false, 3);

        BattleHeaderInput with = BattleHeaderFacts.Of(map, world, view, moment);
        BattleHeaderInput without = BattleHeaderFacts.Of(map, off, view, moment);

        Assert.False(string.IsNullOrEmpty(with.WeatherWord));
        Assert.NotNull(with.WeatherIcon);
        Assert.Null(without.WeatherWord);
        Assert.Null(without.WeatherIcon);
    }

    /// <summary>An ended battle says so.</summary>
    /// <remarks>
    /// <para>Purpose: The quiet-beat note is left out once the battle has ended.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Ended exactly when the view holds an end reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEndedBattleSaysSo()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView world = World(map);
        BattleView view = Battle(BattleSamples.Hex, 1, 1);

        Assert.False(BattleHeaderFacts.Of(map, world, view, new BattleMoment(false, 3)).Ended);
        Assert.True(BattleHeaderFacts.Of(map, world, view with { EndReason = BattleEndReason.Quiet }, new BattleMoment(false, 3)).Ended);
    }
}
