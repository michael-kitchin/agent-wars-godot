using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests weather attrition.</summary>
/// <remarks>
/// <para>Purpose: Holds who rolls, the odds of each map and level, and that the rolls use a sequence of their own.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A step lost on a face at or below the threshold.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherAttritionTests
{
    /// <summary>A hex, a month that snows on it, and a birth hex with no weather tags.</summary>
    /// <param name="Map">The map.</param>
    /// <param name="State">A state with step losses on, no units and the chosen month.</param>
    /// <param name="Snowy">The hex under snow.</param>
    /// <param name="Plain">A birth hex that tags no weather.</param>
    private sealed record Scene(GameMap Map, MatchState State, HexCell Snowy, HexCell Plain);

    /// <summary>Builds a scene under snow.</summary>
    /// <param name="mapId">The map.</param>
    /// <param name="level">The weather bonus.</param>
    private static Scene Start(string mapId, BonusLevel level = BonusLevel.High)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.StartOn(mapId, false, SeatKind.Ai, SeatKind.Ai);
        HexCell plain = map.Hexes.Keys.Order().First(cell => WeatherRules.TagsFor(map, cell).IsEmpty);
        (HexCell snowy, int month) = map.Hexes.Keys.Order()
            .SelectMany(cell => Enumerable.Range(1, 12).Select(month => (Cell: cell, Month: month)))
            .First(row => WeatherRules.StateAt(map, row.Cell, opening.TurnNumber, row.Month) == WeatherState.Snow);
        MatchState state = opening with
        {
            Units = [],
            Settings = opening.Settings with { StepLosses = true, Bonuses = opening.Settings.Bonuses with { Weather = level, StartMonth = month } },
            Control = opening.Control.Remove(snowy),
        };
        return new Scene(map, state, snowy, plain);
    }

    /// <summary>A unit under the snow, born to no weather.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="number">The unit number.</param>
    private static MatchUnit Unit(Scene scene, UnitType type = UnitType.Infantry, int number = 1) =>
        MercenaryFixture.Unit(scene.State, Owner.Of(new SeatId(1)), scene.State.Seats[0].Code, type, scene.Snowy, number)
            with { Origin = new UnitOrigin(scene.Plain, null, AgentWars.Core.Terrain.TerrainKind.Plains, false) };

    /// <summary>Runs attrition on a unit with a scripted draw.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="draw">The draw, from 0 to 1.</param>
    /// <param name="units">The units.</param>
    private static (AttritionResult Result, RememberingRandomSources Random) Run(Scene scene, double draw, params MatchUnit[] units) => Run(scene, scene.State with { Units = [.. units] }, draw);

    /// <summary>Runs attrition on a state.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="state">The state.</param>
    /// <param name="draw">The draw.</param>
    private static (AttritionResult Result, RememberingRandomSources Random) Run(Scene scene, MatchState state, double draw)
    {
        var random = new RememberingRandomSources(new Fixed(draw));
        return (WeatherAttrition.Run(scene.Map, state, state.TurnNumber, random), random);
    }

    /// <summary>Sources that always draw one value.</summary>
    /// <param name="value">The value.</param>
    private sealed class Fixed(double value) : IRandomSources
    {
        /// <inheritdoc/>
        public IRandomSource Open(RandomSequence stream) => new ScriptedRandomSource(value);
    }

    /// <summary>The odds of each map and level.</summary>
    /// <param name="mapId">The map.</param>
    /// <param name="level">The weather bonus.</param>
    /// <param name="draw">The draw, which gives the face.</param>
    /// <param name="loses">Whether the unit loses a step.</param>
    [Theory]
    [InlineData("western_europe", BonusLevel.High, 0.2, true)]
    [InlineData("western_europe", BonusLevel.High, 0.25, false)]
    [InlineData("western_europe", BonusLevel.Low, 0.05, true)]
    [InlineData("western_europe", BonusLevel.Low, 0.1, false)]
    [InlineData("global", BonusLevel.High, 0.99, true)]
    [InlineData("global", BonusLevel.Low, 0.45, true)]
    [InlineData("global", BonusLevel.Low, 0.5, false)]
    public void AStepIsLostAtOrBelowTheThreshold(string mapId, BonusLevel level, double draw, bool loses)
    {
        Scene scene = Start(mapId, level);

        (AttritionResult result, _) = Run(scene, draw, Unit(scene));

        Assert.Equal(loses ? 1 : 0, Assert.Single(result.State.Units).StepsLost);
        Assert.Equal(loses ? 1 : 0, result.Losses.Length);
    }

    /// <summary>A Veteran soldier takes no weather loss and draws nothing, while a Green one beside it loses a step.</summary>
    [Fact]
    public void AVeteranSoldierNeverRollsForWeather()
    {
        Scene scene = Start("global");
        MatchUnit green = Unit(scene);
        MatchUnit veteran = Unit(scene, UnitType.Infantry, 2);
        MatchState state = scene.State with
        {
            Units = [green, veteran],
            ServiceRecords = scene.State.ServiceRecords.SetItem(veteran.Id, new AgentWars.Core.Service.ServiceRecord { FightsUnderFire = 5 }),
        };

        (AttritionResult result, RememberingRandomSources random) = Run(scene, state, 0.0);

        Assert.Equal(green.Id, Assert.Single(result.Losses).Unit);
        Assert.Single(random.Streams.SelectMany(row => row.Values));
        Assert.False(AttritionRules.IsExposed(scene.Map, state, veteran, state.TurnNumber));
        Assert.True(AttritionRules.IsExposed(scene.Map, state, green, state.TurnNumber));
    }

    /// <summary>Who does not roll draws nothing.</summary>
    [Fact]
    public void UnitsThatAreNotExposedDrawNothing()
    {
        Scene scene = Start("western_europe");
        MatchUnit infantry = Unit(scene);
        MatchState city = scene.State with
        {
            Control = scene.State.Control.SetItem(scene.Snowy, infantry.Owner),
            Infrastructure = scene.State.Infrastructure.SetItem(scene.Snowy, new HexInfrastructure(scene.Map.Profile.Rules.NavalMinUrbanCells, 0, 0)),
            Units = [infantry],
        };
        MatchUnit[] safe =
        [
            infantry with { StepsLost = 1 },
            Unit(scene, UnitType.Naval),
            Unit(scene, UnitType.Air),
            infantry with { Carrier = infantry.Id },
            infantry with { Owner = Owner.Neutral },
        ];

        foreach (MatchUnit unit in safe)
        {
            Assert.Empty(Run(scene, 0.0, unit).Random.Streams);
        }

        Assert.Empty(Run(scene, city, 0.0).Random.Streams);
        MatchState smaller = city with { Infrastructure = city.Infrastructure.SetItem(scene.Snowy, new HexInfrastructure(scene.Map.Profile.Rules.NavalMinUrbanCells - 1, 0, 0)) };
        Assert.Single(Run(scene, smaller, 0.0).Result.Losses);
        MatchState off = scene.State with { Settings = scene.State.Settings with { StepLosses = false }, Units = [infantry] };
        Assert.Empty(Run(scene, off, 0.0).Random.Streams);
        MatchState still = scene.State with { Settings = scene.State.Settings with { Bonuses = scene.State.Settings.Bonuses with { Weather = BonusLevel.Off } }, Units = [infantry] };
        Assert.Empty(Run(scene, still, 0.0).Random.Streams);
    }

    /// <summary>A tagged unit and mild weather do not roll.</summary>
    [Fact]
    public void ATaggedUnitAndMildWeatherDoNotRoll()
    {
        Scene scene = Start("global");
        HexCell snowBorn = scene.Map.Hexes.Keys.Order().First(cell => WeatherRules.TagsFor(scene.Map, cell).Contains(WeatherState.Snow));
        MatchUnit tagged = Unit(scene) with { Origin = new UnitOrigin(snowBorn, null, AgentWars.Core.Terrain.TerrainKind.Plains, false) };
        Assert.Empty(Run(scene, 0.0, tagged).Random.Streams);

        HexCell mild = scene.Map.Hexes.Keys.Order().First(cell => WeatherRules.StateAt(scene.Map, cell, scene.State.TurnNumber, scene.State.Settings.Bonuses.StartMonth) == WeatherState.Mild);
        Assert.Empty(Run(scene, 0.0, Unit(scene) with { Cell = mild }).Random.Streams);
    }

    /// <summary>Attrition draws from its own sequence, so it moves no combat die.</summary>
    [Fact]
    public void AttritionNeverMovesACombatDie()
    {
        Scene scene = Start("global");
        HexCell fight = scene.Map.Hexes.Keys.Order().First(cell => cell != scene.Snowy);
        MatchUnit first = Unit(scene) with { Cell = fight };
        MatchUnit second = MercenaryFixture.Unit(scene.State, Owner.Of(new SeatId(2)), scene.State.Seats[1].Code, UnitType.Infantry, fight, 2);
        var without = new RememberingRandomSources(new SeededRandomSources());
        var with = new RememberingRandomSources(new SeededRandomSources());
        Dictionary<SeatId, OrderSet> none = [];

        StrategicTurn.Resolve(scene.State with { Units = [first, second] }, scene.Map, none, without);
        StrategicTurn.Resolve(scene.State with { Units = [first, second, Unit(scene, UnitType.Armor, 3)] }, scene.Map, none, with);

        Assert.NotEmpty(with.Drawn(RandomPurpose.WeatherAttrition));
        Assert.Equal(without.Drawn(RandomPurpose.Combat), with.Drawn(RandomPurpose.Combat));
    }
}
