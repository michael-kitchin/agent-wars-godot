using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Checks which continents a seat is told about for fights it did not see.</summary>
/// <remarks>
/// <para>Purpose: A player is told only where fights it did not see happened, as a continent, and the host works that out.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: A fight in sight, one that the seat took part in, and one on fog off leave no name. A fight out of sight leaves the continent of its hex, sorted and without repeats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnseenBattlesTests
{
    /// <summary>The continents that the sample map names.</summary>
    private static readonly string[] Continents = ["Europe", "Africa"];

    /// <summary>Makes a scene with two seats and a continent for each of two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here.</para>
    /// <para>When to use: As the first line of a test.</para>
    /// <para>Expected outcome: The scene, a map that names the continent of two land hexes, and those hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (CombatScene Scene, GameMap Map, HexCell First, HexCell Second, HexCell Third) Start()
    {
        var scene = new CombatScene(2);
        HexCell first = scene.Land(0);
        HexCell second = scene.Land(3);
        HexCell third = scene.Land(6);
        var places = new Dictionary<HexCell, HexPlace>
        {
            [first] = new(ImmutableArray<CaptionPart>.Empty, [Continents[0]]),
            [second] = new(ImmutableArray<CaptionPart>.Empty, [Continents[1]]),
        };
        return (scene, scene.Map with { Places = places.ToFrozenDictionary() }, first, second, third);
    }

    /// <summary>Adds the loss of a unit of the other seat on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A loss is a fight that took a life.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The ledger holds a loss on the hex, caused by the given owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    /// <param name="ledger">The ledger.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="victim">The seat whose unit is lost.</param>
    /// <param name="by">The seat that killed it.</param>
    private static void Lose(CombatScene scene, CombatLedger ledger, HexCell cell, int victim, int by)
    {
        MatchUnit unit = scene.Place(victim, UnitType.Infantry, cell);
        ledger.Losses.Add(new UnitLoss(unit.Id, scene.OwnerOf(victim), cell, LossCause.Melee, scene.OwnerOf(by)));
    }

    /// <summary>A fight on a hex the seat sees leaves no name.</summary>
    /// <remarks>
    /// <para>Purpose: The player saw it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFightInSightIsNotReported()
    {
        (CombatScene scene, GameMap map, HexCell first, _, _) = Start();
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, first, 2, 2);

        ImmutableArray<string> names = UnseenBattles.For(map, ledger, cell => cell == first, scene.OwnerOf(1));

        Assert.Empty(names);
        await Task.CompletedTask;
    }

    /// <summary>A fight on a hex the seat does not see leaves the continent of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: The player is told where it happened and nothing else.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFightOutOfSightNamesItsContinent()
    {
        (CombatScene scene, GameMap map, HexCell first, _, _) = Start();
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, first, 2, 2);

        ImmutableArray<string> names = UnseenBattles.For(map, ledger, _ => false, scene.OwnerOf(1));

        Assert.Equal(["Europe"], names);
        await Task.CompletedTask;
    }

    /// <summary>A fight where the seat lost a unit, or killed one, leaves no name.</summary>
    /// <remarks>
    /// <para>Purpose: The player knows its own fights, in sight or not.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFightTheSeatTookPartInIsNotReported()
    {
        (CombatScene scene, GameMap map, HexCell first, HexCell second, _) = Start();
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, first, 1, 2);
        Lose(scene, ledger, second, 2, 1);

        ImmutableArray<string> names = UnseenBattles.For(map, ledger, _ => false, scene.OwnerOf(1));

        Assert.Empty(names);
        await Task.CompletedTask;
    }

    /// <summary>Two fights on one continent and one on another give two sorted names.</summary>
    /// <remarks>
    /// <para>Purpose: Neither the order nor a repeat may tell how many fights there were or in what order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Africa then Europe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task NamesAreSortedWithoutRepeats()
    {
        (CombatScene scene, GameMap map, HexCell first, HexCell second, HexCell third) = Start();
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, first, 2, 2);
        Lose(scene, ledger, second, 2, 2);
        Lose(scene, ledger, third, 2, 2);
        ledger.Shots.Add(new ShotRecord(scene.OwnerOf(2), third, first, false, false));

        ImmutableArray<string> names = UnseenBattles.For(map, ledger, _ => false, scene.OwnerOf(1));

        Assert.Equal(["", "Africa", "Europe"], names);
        await Task.CompletedTask;
    }

    /// <summary>A hex that no continent covers is reported as an empty name.</summary>
    /// <remarks>
    /// <para>Purpose: Electron says an unidentified continent then.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFightOnAHexWithoutAContinentGivesOneEmptyName()
    {
        (CombatScene scene, GameMap map, _, _, HexCell third) = Start();
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, third, 2, 2);

        ImmutableArray<string> names = UnseenBattles.For(map, ledger, _ => false, scene.OwnerOf(1));

        Assert.Equal([""], names);
        await Task.CompletedTask;
    }

    /// <summary>The same continent gives the same list wherever the fight was.</summary>
    /// <remarks>
    /// <para>Purpose: The list must not tell where in the continent it was.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheListStaysTheSameWhenTheFightMovesWithinItsContinent()
    {
        (CombatScene scene, GameMap map, HexCell first, _, _) = Start();
        HexCell near = scene.Land(1);
        FrozenDictionary<HexCell, HexPlace> places = map.Places.ToDictionary(pair => pair.Key, pair => pair.Value).Concat([KeyValuePair.Create(near, map.Places[first])]).ToFrozenDictionary();
        GameMap both = map with { Places = places };
        CombatLedger one = scene.Ledger().Ledger;
        Lose(scene, one, first, 2, 2);
        CombatLedger two = scene.Ledger().Ledger;
        Lose(scene, two, near, 2, 2);

        Assert.Equal(UnseenBattles.For(both, one, _ => false, scene.OwnerOf(1)), UnseenBattles.For(both, two, _ => false, scene.OwnerOf(1)));
        await Task.CompletedTask;
    }

    /// <summary>A real playback with fog of war off has no unseen battle.</summary>
    /// <remarks>
    /// <para>Purpose: Every hex is in sight then.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The list of the playback is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WithFogOffTheTurnPlaybackHoldsNone()
    {
        var scene = new CombatScene(2);
        CombatLedger ledger = scene.Ledger().Ledger;
        Lose(scene, ledger, scene.Land(5), 2, 2);

        ImmutableArray<string> names = UnseenBattles.For(scene.Map, ledger, _ => true, scene.OwnerOf(1));

        Assert.Empty(names);
        await Task.CompletedTask;
    }
}
