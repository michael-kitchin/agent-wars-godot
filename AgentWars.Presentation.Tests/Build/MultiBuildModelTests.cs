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

/// <summary>Checks what the multi-hex build popup shows and the edits it makes.</summary>
/// <remarks>
/// <para>Purpose: The popup holds one template queue that is written to every selected hex.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The lines, rows, template changes and edits read as the reference reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MultiBuildModelTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public MultiBuildModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes seat 1's planning state and finds three hexes it controls that can build.</summary>
    /// <remarks>
    /// <para>Purpose: Every model test needs such hexes.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the state, the hexes and made-up codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchState State, ImmutableArray<HexCell> Hexes, Dictionary<HexCell, string> Codes) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState state = PlanningState.From(map, OpeningMatch.ViewOf(map, opening, 1));
        ImmutableArray<HexCell> hexes = [.. state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Where(hex => BuildRules.AvailableItems(map, state, hex).Length > 1).Take(3)];
        return (map, state, hexes, new Dictionary<HexCell, string> { [hexes[0]] = "AA", [hexes[1]] = "BB", [hexes[2]] = "CC" });
    }

    /// <summary>A type choice says how many selected hexes can build it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes all hexes, 1 hex or n hexes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The label follows the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OptionLabelsSayHowManyHexesCanBuildAType()
    {
        Assert.Equal("Armor (all hexes)", MultiBuildModel.OptionLabel(QueueItem.Armor, 3, 3));
        Assert.Equal("Naval (1 hex)", MultiBuildModel.OptionLabel(QueueItem.Naval, 1, 3));
        Assert.Equal("Naval (2 hexes)", MultiBuildModel.OptionLabel(QueueItem.Naval, 2, 3));
        Assert.Equal("Air (0 hexes)", MultiBuildModel.OptionLabel(QueueItem.Air, 0, 3));
    }

    /// <summary>The first line names the selected hexes and counts them.</summary>
    /// <remarks>
    /// <para>Purpose: Two use and, three or more use a serial comma.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line reads (AA) and (BB) (2 hexes), and (AA), (BB), and (CC) (3 hexes).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCodesLineJoinsTheHexesAsTheReferenceDoes()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        Assert.Equal("(AA) and (BB) (2 hexes)", MultiBuildModel.Create(map, state, new SeatId(1), hexes[..2], [], codes)!.CodesText);
        Assert.Equal("(AA), (BB), and (CC) (3 hexes)", MultiBuildModel.Create(map, state, new SeatId(1), hexes, [], codes)!.CodesText);
    }

    /// <summary>The production line adds the hexes up, and an empty template says none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference labels the line Production and sums the urban counts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The total with the mark, and (none) for the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProductionIsTheTotalAndAnEmptyTemplateReadsNone()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        MultiBuildModel model = MultiBuildModel.Create(map, state, new SeatId(1), hexes, [], codes)!;
        Assert.Equal(BuildPopupTexts.Production(hexes.Sum(hex => state.Infrastructure[hex].UrbanCells)) + " / turn", model.ProductionText);
        Assert.Equal("(none)", model.QueueText);
        Assert.Empty(model.Rows);
    }

    /// <summary>The queue line shows the template cost and the turns across the hexes.</summary>
    /// <remarks>
    /// <para>Purpose: One number when every hex takes as long, else a range.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cost has the mark, and the turns read as a number or a range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheQueueLineShowsTheCostAndTheRangeOfTurns()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Infantry, 2)];
        string text = MultiBuildModel.Create(map, state, new SeatId(1), hexes, template, codes)!.QueueText;
        Assert.StartsWith(BuildPopupTexts.Production(2 * map.Profile.Rules.InfantryCost) + " / ", text, StringComparison.Ordinal);
        Assert.EndsWith(" turns", text, StringComparison.Ordinal);
    }

    /// <summary>A row offers what at least one hex can build, and always its own item.</summary>
    /// <remarks>
    /// <para>Purpose: A row whose item no hex can build must not read as blank.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The options hold the union and the row item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsListTheUnionOfWhatTheHexesCanBuildAndTheirOwnItem()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        QueueItem missing = Enum.GetValues<QueueItem>().FirstOrDefault(item => !hexes.Any(hex => BuildRules.AvailableItems(map, state, hex).Contains(item)));
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Infantry, 1), new QueueEntry(missing, 1)];
        MultiBuildModel model = MultiBuildModel.Create(map, state, new SeatId(1), hexes, template, codes)!;
        Assert.Contains(model.Rows[1].Options, option => option.Item == missing);
        Assert.All(model.Union, item => Assert.Contains(model.Rows[0].Options, option => option.Item == item));
    }

    /// <summary>Keep building is enabled only when every hex can arm it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference ticks it only when every hex already keeps building.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Disabled while one hex has an empty queue, enabled once each has a row, and unticked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepBuildingNeedsEveryHexToHaveARowOrToKeepBuilding()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        MatchState queued = state with { Production = state.Production.SetItem(hexes[0], new HexProduction([new QueueEntry(QueueItem.Infantry, 1)], 0, null)) };
        Assert.False(MultiBuildModel.Create(map, queued, new SeatId(1), hexes[..2], [], codes)!.KeepEnabled);
        foreach (HexCell hex in hexes)
        {
         queued = queued with { Production = queued.Production.SetItem(hex, new HexProduction([new QueueEntry(QueueItem.Infantry, 1)], 0, null)) };
        }

        MultiBuildModel all = MultiBuildModel.Create(map, queued, new SeatId(1), hexes, [], codes)!;
        Assert.True(all.KeepEnabled);
        Assert.False(all.KeepBuilding);
    }

    /// <summary>An observer or a knocked-out seat has no multi-hex popup.</summary>
    /// <remarks>
    /// <para>Purpose: It opens only for a seat that can still play.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserversAndKnockedOutSeatsGetNoPopup()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        Assert.Null(MultiBuildModel.Create(map, state, null, hexes, [], codes));
        MatchState out1 = state with { Seats = [.. state.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) } : seat)] };
        Assert.Null(MultiBuildModel.Create(map, out1, new SeatId(1), hexes, [], codes));
    }

    /// <summary>Each control changes one row of the template.</summary>
    /// <remarks>
    /// <para>Purpose: Add starts as the first item any hex can build, and a change to a row leaves the others.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The templates read as the controls ask.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TemplateChangesReplaceOneRowAtATime()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, Dictionary<HexCell, string> codes) = Start();
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Infantry, 2), new QueueEntry(QueueItem.Credits, 1)];
        MultiBuildModel model = MultiBuildModel.Create(map, state, new SeatId(1), hexes, template, codes)!;
        Assert.Equal(new QueueEntry(model.Union[0], 1), MultiBuildChange.Add(model)!.Value[2]);
        Assert.Equal(QueueItem.Armor, MultiBuildChange.SetItem(model, 0, QueueItem.Armor)[0].Item);
        Assert.Equal(40, MultiBuildChange.SetCount(model, 1, "400")[1].Count);
        Assert.Equal([template[1]], MultiBuildChange.Remove(model, 0));
    }

    /// <summary>A template and Keep building each make one edit for every hex.</summary>
    /// <remarks>
    /// <para>Purpose: The host answers each edit on its own, so one refusal leaves the others.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each edit names its hex and holds the whole template.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATemplateIsWrittenToEveryHexAsOneEditEach()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, _) = Start();
        ImmutableArray<QueueEntry> template = [new QueueEntry(QueueItem.Infantry, 2)];
        ImmutableArray<SeatEdit> edits = MultiBuildChange.Apply(map, state, hexes, template);
        Assert.Equal(hexes.Length, edits.Length);
        Assert.Equal(new SetQueueEdit(hexes[1], template).Cell, ((SetQueueEdit)edits[1]).Cell);
        Assert.All(edits, edit => Assert.Equal(template, ((SetQueueEdit)edit).Entries));
    }

    /// <summary>The template starts as the queue of the hex whose popup was open.</summary>
    /// <remarks>
    /// <para>Purpose: A second hex joining copies that queue onto itself.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The seed holds the same entries as the single popup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeedIsTheQueueOfTheOpenHex()
    {
        (GameMap map, MatchState state, ImmutableArray<HexCell> hexes, _) = Start();
        MatchState queued = state with { Production = state.Production.SetItem(hexes[0], new HexProduction([new QueueEntry(QueueItem.Infantry, 3), new QueueEntry(QueueItem.Credits, 1)], 0, null)) };
        BuildPopupModel single = BuildPopupModel.Create(map, queued, new SeatId(1), hexes[0], null, null)!;
        Assert.Equal([new QueueEntry(QueueItem.Infantry, 3), new QueueEntry(QueueItem.Credits, 1)], MultiBuildChange.Seed(single));
    }
}
