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

/// <summary>Tests of a count that a build popup sends after its queue changed.</summary>
/// <remarks>
/// <para>Purpose: A count field also sends when its popup is drawn again, and the count must not undo the change that drew it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The count lands on the newest queue, or is dropped when its row now holds another item.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class StaleCountTests(MapFixture maps)
{
    /// <summary>Makes a match where seat 1 holds two hexes that build more than one item.</summary>
    private (GameMap Map, MatchState State, ImmutableArray<HexCell> Hexes) Start()
    {
        GameMap map = maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState state = PlanningState.From(map, OpeningMatch.ViewOf(map, opening, 1));
        ImmutableArray<HexCell> hexes = [.. state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Where(hex => BuildRules.AvailableItems(map, state, hex).Length > 1).Take(2)];
        return (map, state, hexes);
    }

    /// <summary>Gives a state where one hex has a queue.</summary>
    /// <param name="state">The state.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="entries">The queue.</param>
    private static MatchState Queued(MatchState state, HexCell hex, params QueueEntry[] entries) =>
        state with { Production = state.Production.SetItem(hex, new HexProduction([.. entries], 0, null)) };

    /// <summary>A multi-hex count lands on the newest template, keeping a row added since.</summary>
    /// <remarks>
    /// <para>Purpose: A press on + while a count was typed draws the popup again, and the count must not take the new row away.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The newest template with the count, and null when the row holds another item, is gone, or keeps its count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMultiHexCountLandsOnTheNewestTemplate()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes) = Start();
        ImmutableArray<QueueEntry> drawnTemplate = [new QueueEntry(QueueItem.Infantry, 1)];
        MultiBuildModel drawn = MultiBuildModel.Create(map, state, new SeatId(1), hexes, drawnTemplate, new Dictionary<HexCell, string>())!;

        ImmutableArray<QueueEntry>? kept = StaleCount.ForTemplate(drawn, [new QueueEntry(QueueItem.Infantry, 1), new QueueEntry(QueueItem.Credits, 1)], 0, "4");

        Assert.Equal([new QueueEntry(QueueItem.Infantry, 4), new QueueEntry(QueueItem.Credits, 1)], kept!.Value);
        Assert.Null(StaleCount.ForTemplate(drawn, [new QueueEntry(QueueItem.Credits, 1)], 0, "4"));
        Assert.Null(StaleCount.ForTemplate(drawn, [], 0, "4"));
        Assert.Null(StaleCount.ForTemplate(drawn, drawnTemplate, 0, "1"));
    }

    /// <summary>A single hex's count lands on the newest queue of the hex.</summary>
    /// <remarks>
    /// <para>Purpose: A new view that arrives while a count is typed draws the popup again, and the count must not undo what the view brought.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An edit of the newest queue, and null when the hex no longer builds or the row holds another item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASingleHexCountLandsOnTheNewestQueue()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes) = Start();
        HexCell hex = hexes[0];
        BuildPopupModel drawn = BuildPopupModel.Create(map, Queued(state, hex, new QueueEntry(QueueItem.Infantry, 3)), new SeatId(1), hex, null, null)!;
        BuildPopupModel newest = BuildPopupModel.Create(map, Queued(state, hex, new QueueEntry(QueueItem.Infantry, 3), new QueueEntry(QueueItem.Credits, 1)), new SeatId(1), hex, null, null)!;
        BuildPopupModel changed = BuildPopupModel.Create(map, Queued(state, hex, new QueueEntry(QueueItem.Credits, 1)), new SeatId(1), hex, null, null)!;

        SetQueueEdit? edit = StaleCount.ForQueue(drawn, newest, 0, "5");

        Assert.Equal([new QueueEntry(QueueItem.Infantry, 5), new QueueEntry(QueueItem.Credits, 1)], edit!.Entries);
        Assert.Null(StaleCount.ForQueue(drawn, null, 0, "5"));
        Assert.Null(StaleCount.ForQueue(drawn, changed, 0, "5"));
    }

    /// <summary>A count is dropped when a row was removed, because the row at its index may be another of the same item.</summary>
    /// <remarks>
    /// <para>Purpose: In a queue of three infantry rows, removing the first moves the third up, and a count typed in the second must not land on it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for both popups.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountIsDroppedAfterARowWasRemoved()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes) = Start();
        ImmutableArray<QueueEntry> three = [new QueueEntry(QueueItem.Infantry, 1), new QueueEntry(QueueItem.Infantry, 1), new QueueEntry(QueueItem.Infantry, 1)];
        MultiBuildModel drawn = MultiBuildModel.Create(map, state, new SeatId(1), hexes, three, new Dictionary<HexCell, string>())!;
        Assert.Null(StaleCount.ForTemplate(drawn, three[1..], 1, "4"));

        HexCell hex = hexes[0];
        BuildPopupModel single = BuildPopupModel.Create(map, Queued(state, hex, [.. three]), new SeatId(1), hex, null, null)!;
        BuildPopupModel shorter = BuildPopupModel.Create(map, Queued(state, hex, [.. three[1..]]), new SeatId(1), hex, null, null)!;
        Assert.Null(StaleCount.ForQueue(single, shorter, 1, "4"));
    }
}
