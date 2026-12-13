using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Checks each branch of the queue pruning that follows a loss of infrastructure.</summary>
/// <remarks>
/// <para>Purpose: Guards the order of the reference's pruning: clear, allowed items, empty queue, dropped rows, kept item.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: One case for each branch.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class QueuePruningTests
{
    /// <summary>Makes a map, a land hex of it and a state with the given counts and production there.</summary>
    /// <remarks>
    /// <para>Purpose: The pruning reads only the counts, the production and the fortified cells of the hex.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The three values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="infra">The hex's current counts.</param>
    /// <param name="production">The hex's production.</param>
    private static (GameMap Map, MatchState State, HexCell Hex) Start(HexInfrastructure infra, HexProduction production)
    {
        GameMap map = TestMaps.Create(urbanCellsPerHex: 30);
        HexCell hex = map.Hexes.Values.First(candidate => candidate.Role == HexRole.MemberLand).Cell;
        var state = new MatchState("test_map", 1, new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [], [])
        {
            Infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(hex, infra),
        };
        return (map, state.WithProduction(hex, production), hex);
    }

    /// <summary>A hex with no city cell left loses its queue, points and kept item.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the first branch.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No production entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutCityCellsEverythingIsCleared()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(new HexInfrastructure(0, 0, 0), new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 7, QueueItem.Infantry));
        Assert.False(QueuePruning.Apply(map, state, hex).Production.ContainsKey(hex));
    }

    /// <summary>A queued ship stays when the port has no water next to it.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that pruning treats sea access as present.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The naval row is kept while the seaport stands, and dropped when it is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalRowStaysWhileTheSeaportStandsWhateverTheSeaAccess()
    {
        HexProduction queue = new([new QueueEntry(QueueItem.Naval, 1), new QueueEntry(QueueItem.Infantry, 1)], 3, null);
        (GameMap map, MatchState state, HexCell hex) = Start(new HexInfrastructure(30, 0, 1), queue);
        Assert.Equal(2, QueuePruning.Apply(map, state, hex).Production[hex].Queue.Length);
        (GameMap map2, MatchState state2, HexCell hex2) = Start(new HexInfrastructure(30, 0, 0), queue);
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 1)], QueuePruning.Apply(map2, state2, hex2).Production[hex2].Queue);
    }

    /// <summary>With an empty queue a kept item that is no longer allowed is dropped, and points stay.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the empty queue branch.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No kept item and the same points. An allowed kept item stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyQueueStopsKeepingAnItemThatIsGone()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(new HexInfrastructure(30, 0, 0), new HexProduction([], 5, QueueItem.Air));
        HexProduction pruned = QueuePruning.Apply(map, state, hex).Production[hex];
        Assert.Null(pruned.KeepBuilding);
        Assert.Equal(5, pruned.StoredPoints);
        (GameMap map2, MatchState state2, HexCell hex2) = Start(new HexInfrastructure(30, 1, 0), new HexProduction([], 5, QueueItem.Air));
        Assert.Equal(QueueItem.Air, QueuePruning.Apply(map2, state2, hex2).Production[hex2].KeepBuilding);
    }

    /// <summary>Rows that are not allowed are dropped, and a kept item follows the last row.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the branch with rows left.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air row is dropped, the points stay, and the kept item becomes the last row's item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IllegalRowsAreDroppedAndTheKeptItemFollowsTheLastRow()
    {
        HexProduction queue = new([new QueueEntry(QueueItem.Air, 1), new QueueEntry(QueueItem.Infantry, 2)], 4, QueueItem.Air);
        (GameMap map, MatchState state, HexCell hex) = Start(new HexInfrastructure(30, 0, 0), queue);
        HexProduction pruned = QueuePruning.Apply(map, state, hex).Production[hex];
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 2)], pruned.Queue);
        Assert.Equal(QueueItem.Infantry, pruned.KeepBuilding);
        Assert.Equal(4, pruned.StoredPoints);
    }

    /// <summary>When no row is left the hex stops keeping, and its points stay.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the branch where every row is dropped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An empty queue, no kept item, and the same points.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhenNoRowIsLeftTheHexStopsKeepingAndKeepsItsPoints()
    {
        (GameMap map, MatchState state, HexCell hex) = Start(new HexInfrastructure(30, 0, 0), new HexProduction([new QueueEntry(QueueItem.Air, 1)], 4, QueueItem.Air));
        HexProduction pruned = QueuePruning.Apply(map, state, hex).Production[hex];
        Assert.Empty(pruned.Queue);
        Assert.Null(pruned.KeepBuilding);
        Assert.Equal(4, pruned.StoredPoints);
    }
}
