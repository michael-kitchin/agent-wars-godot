using AgentWars.Core.Bonuses;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks what the build popup shows and the edits it makes.</summary>
/// <remarks>
/// <para>Purpose: The popup follows the reference, and the costs and limits come from the core.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The rows, lines, notes and edits read as the reference reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BuildPopupModelTests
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
    public BuildPopupModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes seat 1's planning state and finds a hex it controls that can build.</summary>
    /// <remarks>
    /// <para>Purpose: Every model test needs such a hex.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the state and the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchState State, HexCell Cell) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState state = PlanningState.From(map, OpeningMatch.ViewOf(map, opening, 1));
        HexCell cell = state.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).First(hex => BuildRules.AvailableItems(map, state, hex).Length > 1);
        return (map, state, cell);
    }

    /// <summary>Puts a queue on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The tests start from a chosen queue.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The state with the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="entries">The queue.</param>
    private static MatchState WithQueue(MatchState state, HexCell cell, params QueueEntry[] entries) =>
        state with { Production = state.Production.SetItem(cell, new HexProduction([.. entries], 0, null)) };

    /// <summary>A count field is corrected the way the reference corrects it.</summary>
    /// <remarks>
    /// <para>Purpose: Digits only, two at most, never below 1.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Empty, letters and zero give 1, and long input is cut to two digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SanitizeCountKeepsTwoDigitsFromOneToNinetyNine()
    {
        Assert.Equal("1", BuildPopupTexts.SanitizeCount(null));
        Assert.Equal("1", BuildPopupTexts.SanitizeCount(string.Empty));
        Assert.Equal("1", BuildPopupTexts.SanitizeCount("abc"));
        Assert.Equal("1", BuildPopupTexts.SanitizeCount("00"));
        Assert.Equal("7", BuildPopupTexts.SanitizeCount("7"));
        Assert.Equal("50", BuildPopupTexts.SanitizeCount("500"));
        Assert.Equal("99", BuildPopupTexts.SanitizeCount("a9b9c"));
    }

    /// <summary>Each queue item has a label and its own tip.</summary>
    /// <remarks>
    /// <para>Purpose: A new item must not go without words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Fortification and Credits use their own names, the unit types a capital, and no two tips match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryItemHasALabelAndOneSentence()
    {
        QueueItem[] items = [.. Enum.GetValues<QueueItem>()];
        Assert.Equal("Fortification", BuildPopupTexts.ItemLabel(QueueItem.Fortification));
        Assert.Equal("Credits", BuildPopupTexts.ItemLabel(QueueItem.Credits));
        Assert.Equal("Infantry", BuildPopupTexts.ItemLabel(QueueItem.Infantry));
        Assert.Equal(items.Length, items.Select(BuildPopupTexts.ItemTip).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("Adds 20 credits to the treasury. It is not a unit and does not count toward a unit cap.", BuildPopupTexts.ItemTip(QueueItem.Credits));
    }

    /// <summary>Production and credit amounts are written with their marks.</summary>
    /// <remarks>
    /// <para>Purpose: The reference prefixes them and groups thousands.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text variation selector follows the hammer, and the credit mark has no separator.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AmountsCarryTheirMarksAndSeparators()
    {
        Assert.Equal("\u2692\uFE0E1,234", BuildPopupTexts.Production(1234));
        Assert.Equal("\u00A43", BuildPopupTexts.Credits(3));
        Assert.Equal("a, b, and c", ProseList.WithSerialComma(["a", "b", "c"]));
        Assert.Equal("a and b", ProseList.WithSerialComma(["a", "b"]));
    }

    /// <summary>The turns of a queue follow the production step.</summary>
    /// <remarks>
    /// <para>Purpose: One infantry per turn takes three turns for three, and twice the capacity takes two.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zero for no rows, null when there is no capacity, and the stored points count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void QueueMathCountsTurnsFromTheStoredPointsAndCapacity()
    {
        MapRules rules = _maps.Map("western_europe").Profile.Rules;
        int cost = rules.InfantryCost;
        ImmutableArray<QueueEntry> three = [new QueueEntry(QueueItem.Infantry, 3)];
        Assert.Equal(0, QueueMath.Turns(rules, PlainSettings.Off, [], 0, cost));
        Assert.Null(QueueMath.Turns(rules, PlainSettings.Off, three, 0, 0));
        Assert.Equal(3, QueueMath.Turns(rules, PlainSettings.Off, three, 0, cost));
        Assert.Equal(2, QueueMath.Turns(rules, PlainSettings.Off, three, 0, 2 * cost));
        Assert.Equal(1, QueueMath.Turns(rules, PlainSettings.Off, three, 3 * cost, 1));
        Assert.Equal(3 * cost, QueueMath.TotalCost(rules, PlainSettings.Off, three));
    }

    /// <summary>A map prices items by its own rules.</summary>
    /// <remarks>
    /// <para>Purpose: Regional maps differ from the global one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The total is the sum of the map s own item costs on each map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CostsComeFromTheMapsOwnRules()
    {
        foreach (string id in new[] { "western_europe", "global" })
        {
         MapRules rules = _maps.Map(id).Profile.Rules;
         ImmutableArray<QueueEntry> queue = [new QueueEntry(QueueItem.Armor, 2), new QueueEntry(QueueItem.Naval, 1)];
         Assert.Equal((2 * rules.ArmorCost) + rules.NavalCost, QueueMath.TotalCost(rules, PlainSettings.Off, queue));
        }
    }

    /// <summary>A hex the seat controls shows its production, queue line and rows.</summary>
    /// <remarks>
    /// <para>Purpose: The popup shows what the reference shows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Production reads with the mark and /turn, the queue line holds cost and turns, and each row lists the available items.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABuildHexShowsItsProductionQueueAndRows()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        MatchState queued = WithQueue(state, cell, new QueueEntry(QueueItem.Infantry, 2), new QueueEntry(QueueItem.Credits, 1));
        BuildPopupModel model = BuildPopupModel.Create(map, queued, new SeatId(1), cell, "AB1", "Somewhere")!;
        Assert.True(model.ShowsQueue);
        Assert.Equal("AB1", model.Code);
        Assert.Equal(AgentWars.Presentation.Panels.SelectionPlace.Runs(map, cell), model.NamingRuns);
        Assert.NotNull(model.Flags);
        Assert.StartsWith(BuildPopupTexts.ProductionSign, model.ProductionText, StringComparison.Ordinal);
        Assert.EndsWith(" / turn", model.ProductionText, StringComparison.Ordinal);
        Assert.StartsWith(BuildPopupTexts.ProductionSign, model.QueueText, StringComparison.Ordinal);
        Assert.Equal(2, model.Rows.Length);
        Assert.Equal(BuildRules.AvailableItems(map, queued, cell), model.Rows[0].Options);
        Assert.True(model.KeepEnabled);
        Assert.False(model.KeepBuilding);
    }

    /// <summary>An empty queue says (none) and cannot keep building.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows no rows and a disabled box.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The queue line is (none) and Keep building is disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyQueueReadsNoneAndKeepBuildingIsOff()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        BuildPopupModel model = BuildPopupModel.Create(map, WithQueue(state, cell), new SeatId(1), cell, null, null)!;
        Assert.Equal("(none)", model.QueueText);
        Assert.Empty(model.Rows);
        Assert.False(model.KeepEnabled);
    }

    /// <summary>A row whose item is no longer available still shows it.</summary>
    /// <remarks>
    /// <para>Purpose: A ship queued at a port without sea access must not read as a blank list.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row s own item leads its options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowTheHexCannotBuildStillListsItsItemFirst()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        QueueItem missing = Enum.GetValues<QueueItem>().First(item => !BuildRules.AvailableItems(map, state, cell).Contains(item));
        BuildPopupModel model = BuildPopupModel.Create(map, WithQueue(state, cell, new QueueEntry(missing, 1)), new SeatId(1), cell, null, null)!;
        Assert.Equal(missing, model.Rows[0].Options[0]);
    }

    /// <summary>A hex that the seat does not control shows no queue.</summary>
    /// <remarks>
    /// <para>Purpose: Only the controller edits a queue.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The model says it is not controlled, shows no queue and no pause note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherSidesHexShowsNoQueue()
    {
        (GameMap map, MatchState state, _) = Start();
        HexCell other = state.Control.Where(pair => pair.Value != Owner.Of(new SeatId(1))).Select(pair => pair.Key).First();
        BuildPopupModel model = BuildPopupModel.Create(map, state, new SeatId(1), other, null, null)!;
        Assert.False(model.Controlled);
        Assert.False(model.ShowsQueue);
        Assert.Null(model.PausedNote);
    }

    /// <summary>An observer or a knocked-out seat has no popup.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens it only for a seat that can still play.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for an observer and for a knocked-out seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverAndAKnockedOutSeatGetNoPopup()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        Assert.Null(BuildPopupModel.Create(map, state, null, cell, null, null));
        MatchState out1 = state with { Seats = [.. state.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) } : seat)] };
        Assert.Null(BuildPopupModel.Create(map, out1, new SeatId(1), cell, null, null));
    }

    /// <summary>A queue whose next item is at its unit cap says so.</summary>
    /// <remarks>
    /// <para>Purpose: The pause note names the cap.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The note reads Queue paused: unit cap reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATypeAtItsCapPausesTheQueueWithTheCapNote()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        SideCode side = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1))).Id.Side;
        int cap = UnitCaps.ForSize(state.Settings.Size).For(UnitType.Infantry);
        MatchUnit[] extra = [.. Enumerable.Range(0, cap).Select(index => new MatchUnit(new UnitId(side, UnitType.Infantry, 500 + index), Owner.Of(new SeatId(1)), cell, new UnitOrigin(cell, null, Core.Terrain.TerrainKind.Plains, false), 0))];
        MatchState capped = WithQueue(state with { Units = [.. state.Units, .. extra] }, cell, new QueueEntry(QueueItem.Infantry, 1));
        Assert.Equal("Queue paused: unit cap reached.", BuildPopupModel.Create(map, capped, new SeatId(1), cell, null, null)!.PausedNote);
    }

    /// <summary>Each control makes the host edit for its change.</summary>
    /// <remarks>
    /// <para>Purpose: Add starts a row as the first available item with a count of 1, a type change and a count change replace one row, remove drops it, and a change to nothing makes no edit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The edits hold the whole new queue and the box edit names the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ControlsMakeTheEditsOfTheReference()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        MatchState queued = WithQueue(state, cell, new QueueEntry(QueueItem.Infantry, 2), new QueueEntry(QueueItem.Credits, 1));
        BuildPopupModel model = BuildPopupModel.Create(map, queued, new SeatId(1), cell, null, null)!;
        Assert.Equal(new QueueEntry(model.Available[0], 1), BuildQueueChange.Add(model)!.Entries[2]);
        Assert.Equal(QueueItem.Armor, BuildQueueChange.SetItem(model, 0, QueueItem.Armor)!.Entries[0].Item);
        Assert.Null(BuildQueueChange.SetItem(model, 0, QueueItem.Infantry));
        Assert.Equal(40, BuildQueueChange.SetCount(model, 1, "400")!.Entries[1].Count);
        Assert.Null(BuildQueueChange.SetCount(model, 0, "2"));
        Assert.Equal([new QueueEntry(QueueItem.Credits, 1)], BuildQueueChange.Remove(model, 0).Entries);
        Assert.Equal(new KeepBuildingEdit(cell, true), BuildQueueChange.Keep(model, true));
    }

    /// <summary>The popup names the tier of units a hex makes when the match awards tech.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows Basic or Advanced under the name, and nothing when the bonus is off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null with the bonus off, and a tier with its icon when it is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTechLineNamesTheTierOnlyWhileTheBonusIsOn()
    {
        (GameMap map, MatchState state, HexCell cell) = Start();
        MatchState off = state with { Settings = state.Settings with { Bonuses = MatchBonuses.Default with { Tech = BonusLevel.Off } } };
        MatchState on = state with { Settings = state.Settings with { Bonuses = MatchBonuses.Default with { Tech = BonusLevel.Low } } };
        Assert.Null(BuildPopupModel.Create(map, off, new SeatId(1), cell, null, null)!.TechText);
        BuildPopupModel model = BuildPopupModel.Create(map, on, new SeatId(1), cell, null, null)!;
        Assert.True(model.TechText is "Basic" or "Advanced");
        Assert.NotNull(model.TechIcon);
    }
}
