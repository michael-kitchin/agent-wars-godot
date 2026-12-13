using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Tests what a hex can build and the edits to its queue.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's build queue, production rules, credits rules and sea access cases, and adds cases for another seat's hex and for the resolution phase.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Queues, kept items and refusal texts equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildQueueEditsTests
{
    /// <summary>Seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that edits in most tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>The empty set of rubble cells.</summary>
    /// <remarks>
    /// <para>Purpose: No match has rubble yet.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: An empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<HexCell> NoRubble = [];

    /// <summary>Starts a match and gives seat 1 a hex with a port, an airport and many urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a map, a state and a hex that seat 1 controls.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A map with sea access at the hex, and a planning state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, HexCell Hex) Start()
    {
        GameMap loaded = GameMapLoader.Load(PackFolder.Root(), "caribbean");
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        MatchState opening = MatchSetup.Create(loaded, request, new SeededRandomSources());
        StrategicHex pick = loaded.Hexes.Values.First(candidate => candidate.Role == HexRole.MemberLand && candidate.Infrastructure.UrbanCells >= 4 && !opening.Control.ContainsKey(candidate.Cell));
        GameMap map = loaded with { Hexes = loaded.Hexes.SetItem(pick.Cell, pick with { HasSeaAccess = true }) };
        MatchState state = opening with
        {
            Control = opening.Control.SetItem(pick.Cell, Owner.Of(One)),
            Infrastructure = opening.Infrastructure.SetItem(pick.Cell, new HexInfrastructure(40, 1, 1)),
        };
        return (map, state, pick.Cell);
    }

    /// <summary>Makes the entries of a queue.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The entries in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">Pairs of an item and a count.</param>
    private static ImmutableArray<QueueEntry> Queue(params (QueueItem Item, int Count)[] entries) => [.. entries.Select(entry => new QueueEntry(entry.Item, entry.Count))];

    /// <summary>Reads the queue of a hex as pairs.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare a queue by content.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The entries as pairs, empty when the hex has no production.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="hex">The hex.</param>
    private static (QueueItem, int)[] Entries(MatchState state, HexCell hex) =>
        state.Production.TryGetValue(hex, out HexProduction? found) ? [.. found.Queue.Select(entry => (entry.Item, entry.Count))] : [];

    /// <summary>A queue is set with counts limited to 99 and equal neighbors kept apart.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the template case of the reference's build queue test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Ship 1 then infantry 99 for 1 and 120, and two equal entries stay two.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountIsLimitedAndNeighborsStayApart()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        BuildQueueEditResult result = BuildQueueEdits.SetQueue(map, state, One, hex, Queue((QueueItem.Naval, 1), (QueueItem.Infantry, 120), (QueueItem.Infantry, 0)), NoRubble);
        Assert.True(result.Succeeded);
        Assert.Equal([(QueueItem.Naval, 1), (QueueItem.Infantry, 99), (QueueItem.Infantry, 1)], Entries(result.State, hex));
    }

    /// <summary>Stored points survive a new queue.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps the points of a hex when its queue is replaced.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 17 points before and after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredPointsSurviveANewQueue()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState withPoints = state.WithProduction(hex, new HexProduction([], 17, null));
        BuildQueueEditResult result = BuildQueueEdits.SetQueue(map, withPoints, One, hex, Queue((QueueItem.Infantry, 2)), NoRubble);
        Assert.Equal(17, result.State.Production[hex].StoredPoints);
        Assert.Equal([(QueueItem.Infantry, 2)], Entries(result.State, hex));
    }

    /// <summary>An entry that cannot be built is skipped and the others apply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the skipped list of the template case, for a hex with no seaport.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship is skipped with the reference's unavailable text and infantry applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInlandHexSkipsShips()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState inland = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(10, 0, 0)) };
        BuildQueueEditResult result = BuildQueueEdits.SetQueue(map, inland, One, hex, Queue((QueueItem.Naval, 1), (QueueItem.Infantry, 120)), NoRubble);
        Assert.True(result.Succeeded);
        Assert.Equal([(QueueItem.Infantry, 99)], Entries(result.State, hex));
        SkippedEntry skipped = Assert.Single(result.Skipped);
        Assert.Equal(QueueItem.Naval, skipped.Item);
        Assert.Equal("Unit type \"naval\" is not available for this hex.", skipped.Reason);
    }

    /// <summary>A seaport without sea access keeps its queued ships and refuses new ones.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the template cases of the sea access test, where a queued ship stays at the place of the first refused ship.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The queued ship stays and the new ship is reported with the sea access text. With no queued ship, none is added.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeaportWithoutSeaAccessKeepsQueuedShips()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        BuildQueueEditResult queued = BuildQueueEdits.SetQueue(map, state, One, hex, Queue((QueueItem.Naval, 3), (QueueItem.Infantry, 1)), NoRubble);
        Assert.Equal([(QueueItem.Naval, 3), (QueueItem.Infantry, 1)], Entries(queued.State, hex));

        GameMap landlocked = map with { Hexes = map.Hexes.SetItem(hex, map.Hexes[hex] with { HasSeaAccess = false }) };
        Assert.DoesNotContain(QueueItem.Naval, BuildRules.AvailableItems(landlocked, queued.State, hex, NoRubble));
        BuildQueueEditResult again = BuildQueueEdits.SetQueue(landlocked, queued.State, One, hex, Queue((QueueItem.Infantry, 2), (QueueItem.Naval, 9), (QueueItem.Armor, 1)), NoRubble);
        Assert.Equal([(QueueItem.Infantry, 2), (QueueItem.Naval, 3), (QueueItem.Armor, 1)], Entries(again.State, hex));
        Assert.Equal("Ships cannot be built here: this seaport has no water or coast next to it.", Assert.Single(again.Skipped).Reason);

        BuildQueueEditResult none = BuildQueueEdits.SetQueue(landlocked, state, One, hex, Queue((QueueItem.Naval, 1), (QueueItem.Infantry, 1)), NoRubble);
        Assert.Equal([(QueueItem.Infantry, 1)], Entries(none.State, hex));
    }

    /// <summary>Keep building follows the last queue entry and ends with an empty queue.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the keep building case: arming keeps the last item, a changed queue changes the kept item, and an empty queue turns it off and then refuses it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Infantry, then armor, then off, then a refusal with the reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepBuildingFollowsTheLastEntry()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState queued = BuildQueueEdits.SetQueue(map, state, One, hex, Queue((QueueItem.Infantry, 3)), NoRubble).State;
        BuildQueueEditResult armed = BuildQueueEdits.SetKeepBuilding(map, queued, One, hex, true);
        Assert.Equal(QueueItem.Infantry, armed.State.Production[hex].KeepBuilding);
        MatchState withPoints = armed.State.WithProduction(hex, armed.State.Production[hex] with { StoredPoints = 11 });
        MatchState changed = BuildQueueEdits.SetQueue(map, withPoints, One, hex, Queue((QueueItem.Armor, 3)), NoRubble).State;
        Assert.Equal(QueueItem.Armor, changed.Production[hex].KeepBuilding);
        Assert.Equal(11, changed.Production[hex].StoredPoints);
        MatchState emptied = BuildQueueEdits.SetQueue(map, changed, One, hex, [], NoRubble).State;
        Assert.Null(emptied.Production[hex].KeepBuilding);
        BuildQueueEditResult refused = BuildQueueEdits.SetKeepBuilding(map, emptied, One, hex, true);
        Assert.Equal("Keep building requires at least one queued unit.", refused.Refusal);
        Assert.Same(emptied, refused.State);
    }

    /// <summary>Keep building with an empty queue stays on when it was on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves a kept item alone when its queue is empty, and turning it off clears the item.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The kept item stays, then is cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepBuildingStaysOnWithAnEmptyQueue()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState kept = state.WithProduction(hex, new HexProduction([], 0, QueueItem.Armor));
        BuildQueueEditResult stays = BuildQueueEdits.SetKeepBuilding(map, kept, One, hex, true);
        Assert.True(stays.Succeeded);
        Assert.Equal(QueueItem.Armor, stays.State.Production[hex].KeepBuilding);
        BuildQueueEditResult off = BuildQueueEdits.SetKeepBuilding(map, kept, One, hex, false);
        Assert.False(off.State.Production.ContainsKey(hex));
    }

    /// <summary>Another seat's hex, the resolution phase and a hex off the map are refused.</summary>
    /// <remarks>
    /// <para>Purpose: A queue can be edited only in planning and only by the seat that controls the hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's texts, and the state is not changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EditsAreRefusedForOtherSeatsAndOtherPhases()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        ImmutableArray<QueueEntry> entries = Queue((QueueItem.Infantry, 1));
        BuildQueueEditResult other = BuildQueueEdits.SetQueue(map, state, new SeatId(2), hex, entries, NoRubble);
        Assert.Equal("Only the controlling player can edit this build queue.", other.Refusal);
        Assert.Same(state, other.State);
        MatchState nobody = state with { Control = state.Control.Remove(hex) };
        Assert.Equal("Only the controlling player can edit this build queue.", BuildQueueEdits.SetKeepBuilding(map, nobody, One, hex, false).Refusal);
        MatchState resolving = state with { Phase = MatchPhase.Resolving };
        Assert.Equal("Build queue can only be edited during planning phase.", BuildQueueEdits.SetQueue(map, resolving, One, hex, entries, NoRubble).Refusal);
        Assert.Equal("Build queue can only be edited during planning phase.", BuildQueueEdits.SetKeepBuilding(map, resolving, One, hex, true).Refusal);
        Assert.Equal("That hex is not on the map.", BuildQueueEdits.SetQueue(map, state, One, HexCell.Parse("83391afffffffff"), entries, NoRubble).Refusal);
    }

    /// <summary>A hex with no production refuses a queue with entries.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the no build section case, and checks that a neutral border hex offers nothing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's text for an entry, and success for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexWithNoUrbanCellsBuildsNothing()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        MatchState empty = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(0, 0, 0)) };
        Assert.Empty(BuildRules.AvailableItems(map, empty, hex, NoRubble));
        Assert.Equal("Cannot build here: insufficient production capacity or infrastructure.", BuildQueueEdits.SetQueue(map, empty, One, hex, Queue((QueueItem.Infantry, 1)), NoRubble).Refusal);
        Assert.True(BuildQueueEdits.SetQueue(map, empty, One, hex, [], NoRubble).Succeeded);

        GameMap border = map with { Hexes = map.Hexes.SetItem(hex, map.Hexes[hex] with { Role = HexRole.NeutralBorder }) };
        Assert.Empty(BuildRules.AvailableItems(border, state, hex, NoRubble));
    }

    /// <summary>The available items follow the urban cells, the airport and the fortifiable cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the production rules cases: units in order, then a fortification when a city cell is intact, then Credits.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The list for a large hex, a small hex with no airport, and a hex whose cells are all fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AvailableItemsFollowTheInfrastructure()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        int urban = map.Hexes[hex].Infrastructure.UrbanCells;
        Assert.Equal(urban > 0, BuildRules.AvailableItems(map, state, hex, NoRubble).Contains(QueueItem.Fortification));
        MatchState small = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(1, 0, 0)) };
        ImmutableArray<QueueItem> items = BuildRules.AvailableItems(map, small, hex, NoRubble);
        Assert.Equal(QueueItem.Infantry, items[0]);
        Assert.Equal(QueueItem.Credits, items[^1]);
        Assert.DoesNotContain(QueueItem.Air, items);
        Assert.DoesNotContain(QueueItem.Armor, items);
        MatchState big = state with { Infrastructure = state.Infrastructure.SetItem(hex, new HexInfrastructure(40, 1, 1)) };
        Assert.Equal(
            [QueueItem.Infantry, QueueItem.Armor, QueueItem.Naval, QueueItem.Air, QueueItem.Missile],
            BuildRules.AvailableItems(map, big, hex, NoRubble).Where(item => BuildRules.UnitTypeOf(item) is not null));

        ImmutableSortedSet<HexCell> all = [.. Fortifications.FortifiableCells(map, big, hex, NoRubble)];
        MatchState fortified = big with { FortifiedCells = big.FortifiedCells.SetItem(hex, all) };
        Assert.Equal(all.Count > 0, BuildRules.AvailableItems(map, fortified, hex, NoRubble).Contains(QueueItem.Fortification));
        MatchState noFortified = big;
        Assert.DoesNotContain(QueueItem.Fortification, BuildRules.AvailableItems(map, noFortified, hex, new HashSet<HexCell>(all)));
    }

    /// <summary>A Credits item costs the map's infantry price and pays the global one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the credits rules case and keeps the two prices apart.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The item cost follows the map being played, and the payment is the global infantry cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CreditsCostTheMapPriceAndPayTheGlobalOne()
    {
        MapRules cheap = MapCatalog.Global.Rules with { InfantryCost = 7, ArmorCost = 11 };
        Assert.Equal(7, BuildRules.ItemCost(cheap, QueueItem.Credits));
        Assert.Equal(7, BuildRules.ItemCost(cheap, QueueItem.Fortification));
        Assert.Equal(11, BuildRules.ItemCost(cheap, QueueItem.Armor));
        Assert.Equal(MapCatalog.Global.Rules.InfantryCost, BuildRules.CreditsPerItem);
        Assert.Equal(1, BuildRules.MinimumUrbanCells(cheap, UnitType.Infantry));
        Assert.Equal(MapCatalog.Global.Rules.AdvancedMinUrbanCells, BuildRules.MinimumUrbanCells(cheap, UnitType.Missile));
    }

    /// <summary>A hex is buildable in a home, under a unit or with a fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the buildable rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for a bare outside hex, true for each of the three reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BuildableFollowsHomeUnitsAndFortifications()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        Assert.False(BuildRules.IsBuildable(state, One, hex));
        HexCell home = state.Seats[0].Home.Hexes[0];
        Assert.True(BuildRules.IsBuildable(state, One, home));
        Assert.False(BuildRules.IsBuildable(state, new SeatId(2), home));
        MatchUnit unit = state.Units.First(candidate => candidate.Owner == Owner.Of(One));
        MatchState moved = state with { Units = state.Units.Replace(unit, unit with { Cell = hex }) };
        Assert.True(BuildRules.IsBuildable(moved, One, hex));
        ImmutableSortedSet<HexCell> cell = [Fortifications.FortifiableCells(map, state, hex, NoRubble)[0]];
        MatchState fortified = state with { FortifiedCells = state.FortifiedCells.SetItem(hex, cell) };
        Assert.True(BuildRules.IsBuildable(fortified, new SeatId(2), hex));
    }
}
