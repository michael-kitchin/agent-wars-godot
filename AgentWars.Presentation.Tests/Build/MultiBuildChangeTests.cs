using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks that each hex of a multi-hex change gets only what it can build.</summary>
/// <remarks>
/// <para>Purpose: An entry that a hex cannot build would come back as a refusal toast.</para>
/// <para>When to use: After a change to the multi-hex edits or to what a hex can build.</para>
/// <para>Expected outcome: Each hex's entries are the template cut to what it can build, with the queued ships of a port without sea access kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MultiBuildChangeTests
{
    private static readonly ImmutableArray<QueueEntry> Mixed = [new QueueEntry(QueueItem.Infantry, 1), new QueueEntry(QueueItem.Armor, 2)];

    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    public MultiBuildChangeTests(MapFixture maps) => _maps = maps;

    /// <summary>A hex that can build armor gets both entries and one that cannot gets the infantry alone.</summary>
    [Fact]
    public void EachHexGetsWhatItCanBuildInOrder()
    {
        (GameMap map, MatchState state) = Start();
        HexCell can = Held(map, state, items => items.Contains(QueueItem.Armor));
        HexCell cannot = Held(map, state, items => items.Contains(QueueItem.Infantry) && !items.Contains(QueueItem.Armor));

        Assert.Equal(Mixed, MultiBuildChange.ForHex(map, state, can, Mixed));
        Assert.Equal([Mixed[0]], MultiBuildChange.ForHex(map, state, cannot, Mixed));
    }

    /// <summary>A hex that can build none of the entries gets an empty queue.</summary>
    [Fact]
    public void AHexThatBuildsNoneGetsAnEmptyQueue()
    {
        (GameMap map, MatchState state) = Start();
        HexCell cannot = Held(map, state, items => !items.Contains(QueueItem.Armor));

        Assert.Empty(MultiBuildChange.ForHex(map, state, cannot, [new QueueEntry(QueueItem.Armor, 2)]));
    }

    /// <summary>At a port without sea access, the naval rows stay only while ships are queued there.</summary>
    [Fact]
    public void QueuedShipsKeepTheNavalRows()
    {
        (GameMap map, MatchState state) = Start();

        // Western Europe may have no such port, so one is made: a seaport is put on a controlled hex that has no sea access.
        HexCell inland = state.Control.Keys.Order().First(hex => map.Hexes.TryGetValue(hex, out StrategicHex? row) && !row.HasSeaAccess && row.Role != HexRole.NeutralBorder);
        state = state with { Infrastructure = state.Infrastructure.SetItem(inland, new HexInfrastructure(5, 0, 1)) };
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Naval, 1), new QueueEntry(QueueItem.Credits, 1)];
        MatchState queued = state.WithProduction(inland, new HexProduction([new QueueEntry(QueueItem.Naval, 3)], 0, null));

        Assert.True(BuildRules.NavalBlockedBySeaAccess(map, queued, inland));
        Assert.Equal(template, MultiBuildChange.ForHex(map, queued, inland, template));
        Assert.Equal([template[1]], MultiBuildChange.ForHex(map, state, inland, template));
    }

    /// <summary>One edit for each hex, in order.</summary>
    [Fact]
    public void ApplyMakesOneEditForEachHexInOrder()
    {
        (GameMap map, MatchState state) = Start();
        HexCell can = Held(map, state, items => items.Contains(QueueItem.Armor));
        HexCell cannot = Held(map, state, items => !items.Contains(QueueItem.Armor) && items.Contains(QueueItem.Infantry));

        ImmutableArray<SeatEdit> edits = MultiBuildChange.Apply(map, state, [cannot, can], Mixed);

        Assert.Equal([cannot, can], edits.Select(edit => ((SetQueueEdit)edit).Cell));
        Assert.Equal([1, 2], edits.Select(edit => ((SetQueueEdit)edit).Entries.Length));
    }

    /// <summary>Ticking Keep building passes over a hex whose queue the template leaves empty, and clearing it sends to every hex.</summary>
    [Fact]
    public void KeepBuildingPassesOverAHexThatTheTemplateLeavesEmpty()
    {
        (GameMap map, MatchState state) = Start();
        HexCell can = Held(map, state, items => items.Contains(QueueItem.Armor));
        HexCell cannot = Held(map, state, items => !items.Contains(QueueItem.Armor));
        MultiBuildModel model = Model(map, state, [cannot, can], [new QueueEntry(QueueItem.Armor, 2)]);

        Assert.Equal([new KeepBuildingEdit(can, true)], MultiBuildChange.Keep(model, true));
        Assert.Equal([new KeepBuildingEdit(cannot, false), new KeepBuildingEdit(can, false)], MultiBuildChange.Keep(model, false));
    }

    /// <summary>A hex that already keeps building with an empty queue is still sent the tick, which the host accepts.</summary>
    [Fact]
    public void KeepBuildingStillReachesAHexThatAlreadyKeepsBuilding()
    {
        (GameMap map, MatchState state) = Start();
        HexCell can = Held(map, state, items => items.Contains(QueueItem.Armor));
        HexCell cannot = Held(map, state, items => !items.Contains(QueueItem.Armor) && items.Contains(QueueItem.Infantry));
        state = state.WithProduction(cannot, new HexProduction([], 0, QueueItem.Infantry));
        MultiBuildModel model = Model(map, state, [cannot, can], [new QueueEntry(QueueItem.Armor, 2)]);

        Assert.Equal([new KeepBuildingEdit(cannot, true), new KeepBuildingEdit(can, true)], MultiBuildChange.Keep(model, true));
    }

    /// <summary>When no hex gets a row, ticking Keep building sends nothing.</summary>
    [Fact]
    public void KeepBuildingSendsNothingWhenEveryQueueIsEmpty()
    {
        (GameMap map, MatchState state) = Start();
        HexCell cannot = Held(map, state, items => !items.Contains(QueueItem.Armor));
        HexCell other = state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Order()
            .First(hex => hex != cannot && !BuildRules.AvailableItems(map, state, hex).Contains(QueueItem.Armor));
        MultiBuildModel model = Model(map, state, [cannot, other], [new QueueEntry(QueueItem.Armor, 2)]);

        Assert.Empty(MultiBuildChange.Keep(model, true));
    }

    private static MultiBuildModel Model(GameMap map, MatchState state, ImmutableArray<HexCell> hexes, ImmutableArray<QueueEntry> template) =>
        MultiBuildModel.Create(map, state, new SeatId(1), hexes, template, new Dictionary<HexCell, string>())!;

    private (GameMap Map, MatchState State) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        return (map, PlanningState.From(map, OpeningMatch.ViewOf(map, opening, 1)));
    }

    private static HexCell Held(GameMap map, MatchState state, Func<ImmutableArray<QueueItem>, bool> fits) =>
        state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Order()
            .First(hex => BuildRules.AvailableItems(map, state, hex) is { IsEmpty: false } items && fits(items));
}
