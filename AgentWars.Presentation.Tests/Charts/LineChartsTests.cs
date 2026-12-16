using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Core.Units;
using AgentWars.Presentation.Charts;

namespace AgentWars.Presentation.Tests.Charts;

/// <summary>Tests the rules of the line charts.</summary>
/// <remarks>
/// <para>Purpose: Ported case by case from the reference's matchChartSeries.test.ts and chartsDialogState.ts. Seat 1 is the human, and seats 2 and 3 are the AI sides Iberia and Levant.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LineChartsTests
{
    /// <summary>Makes one side's row whose numbers depend on the seat and turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each chart a value the cases can predict: the built infantry and the hexes grow with the turn, the credits and the cost differ by seat, and seat 2's losses are missing at turn 10.</para>
    /// <para>When to use: By <see cref="Snapshot"/>.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    /// <param name="turn">The turn.</param>
    private static SideStatistics Side(int seat, int turn) => new()
    {
        Seat = new SeatId(seat),
        TurnNumber = turn,
        BuiltUnits = new UnitTally(turn, 2, 0, 1, 0),
        MercenaryUnits = new UnitTally(1, 0, 0, 0, 0),
        Hexes = turn * 2,
        ProductionPerTurn = 5,
        StoredPoints = 3,
        Treasury = seat == 1 ? 100 : 40,
        UpkeepPerTurn = 2,
        UnitsLost = seat == 2 && turn == 10 ? null : 1,
        CostUsd = seat == 1 ? 0 : 0.125,
        IsOut = false,
    };

    /// <summary>Makes a snapshot of turns 10 to 13 with one human and two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The base data of the line chart cases, which a case may reshape one turn at a time.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A snapshot whose current turn is 14, with captures known and no stances, postures or agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shape">A change applied to each turn, or null to keep the turns as made.</param>
    private static ChartsSnapshot Snapshot(Func<ChartTurn, ChartTurn>? shape = null)
    {
        Func<ChartTurn, ChartTurn> change = shape ?? (turn => turn);
        ImmutableArray<ChartTurn> turns = [.. Enumerable.Range(10, 4).Select(turn => change(new ChartTurn(turn, [Side(1, turn), Side(2, turn), Side(3, turn)], [], [], true, [])))];
        return new ChartsSnapshot(ChartsTestData.Seats("HAA"), turns, 14, []);
    }

    /// <summary>Names a seat for the tooltips.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip lines carry the side names that the dialog would show.</para>
    /// <para>When to use: As the name lookup of the tooltip cases.</para>
    /// <para>Expected outcome: You, Iberia, or Levant for any other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private static string Name(SeatId seat) => seat.Number switch { 1 => "You", 2 => "Iberia", _ => "Levant" };

    /// <summary>Reference: built units sums the types, or returns one type.</summary>
    /// <remarks>
    /// <para>Purpose: The unit filter.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Totals 13 to 16 and armor 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BuiltUnitsSumsTheTypesOrReturnsOneType()
    {
        LineChartData total = LineCharts.Data(Snapshot(), LineChartKind.BuiltUnits, null);

        Assert.Equal([10, 11, 12, 13], total.Turns);
        Assert.Equal([13d, 14, 15, 16], total.Series[0].Values.Select(value => value!.Value));
        Assert.Equal([2d, 2, 2, 2], LineCharts.Data(Snapshot(), LineChartKind.BuiltUnits, UnitType.Armor).Series[0].Values.Select(value => value!.Value));
    }

    /// <summary>Reference: model cost lists AI seats only.</summary>
    /// <remarks>
    /// <para>Purpose: A human has no model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seats 2 and 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ModelCostListsAiSidesOnly() =>
        Assert.Equal([2, 3], LineCharts.Data(Snapshot(), LineChartKind.ModelCost, null).Series.Select(series => series.Seat.Number));

    /// <summary>Reference: a null units lost stays null and the tooltip leaves it out of the total.</summary>
    /// <remarks>
    /// <para>Purpose: A gap in the data.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tooltip of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANullUnitsLostStaysNullAndTheTooltipLeavesItOutOfTheTotal()
    {
        LineChartData lost = LineCharts.Data(Snapshot(), LineChartKind.UnitsLost, null);

        Assert.Null(lost.Series[1].Values[0]);
        ChartTooltipText tip = LineCharts.Tooltip(lost, 0, Name, 0);
        Assert.Equal("Turn 10", tip.Heading);
        Assert.Equal(["You: 1", "Iberia: no data", "Levant: 1"], tip.Lines);
        Assert.Equal("Total: 2", tip.Total);
    }

    /// <summary>Reference: tooltip totals use the requested decimals.</summary>
    /// <remarks>
    /// <para>Purpose: Cost prints two decimals.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Total: 180 and Total: 0.25.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TooltipTotalsUseTheRequestedDecimals()
    {
        Assert.Equal("Total: 180", LineCharts.Tooltip(LineCharts.Data(Snapshot(), LineChartKind.Treasury, null), 3, Name, 0).Total);
        Assert.Equal("Total: 0.25", LineCharts.Tooltip(LineCharts.Data(Snapshot(), LineChartKind.ModelCost, null), 3, Name, 2).Total);
    }

    /// <summary>Reference: a turn with no entry for a seat gives null.</summary>
    /// <remarks>
    /// <para>Purpose: A gap where a side has no record in a turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for seat 2 in the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithNoEntryForASeatGivesNull()
    {
        ChartsSnapshot partial = Snapshot() with { Turns = [Snapshot().Turns[0] with { Sides = [.. Snapshot().Turns[0].Sides.Where(side => side.Seat.Number != 2)] }, .. Snapshot().Turns.Skip(1)] };

        Assert.Null(LineCharts.Data(partial, LineChartKind.Hexes, null).Series[1].Values[0]);
    }

    /// <summary>A side that has no record at all is not a line-chart side.</summary>
    /// <remarks>
    /// <para>Purpose: Another human's side is left out of the charts and the legend during a match.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the seats with records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideWithNoRecordIsLeftOut()
    {
        ChartsSnapshot hidden = Snapshot(turn => turn with { Sides = [.. turn.Sides.Where(side => side.Seat.Number != 1)] });

        Assert.Equal([2, 3], LineCharts.Sides(hidden).Select(seat => seat.Seat.Number));
        Assert.Equal([2, 3], LineCharts.Data(hidden, LineChartKind.Hexes, null).Series.Select(series => series.Seat.Number));
    }

    /// <summary>Reference: LINE_CHART_DEFINITIONS.</summary>
    /// <remarks>
    /// <para>Purpose: Nine charts, their titles, dropdowns and decimals.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reference's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNineChartsHaveTheReferencesTitlesAndDropdowns()
    {
        ImmutableArray<LineChartDefinition> definitions = LineCharts.Definitions;

        Assert.Equal(["Built units", "Mercenary units", "Hexes held", "Production per turn", "Stored production points", "Credits", "Upkeep per turn", "Units lost per turn", "Model cost so far (USD)"], definitions.Select(definition => definition.Title));
        Assert.Equal(["Total", "Infantry", "Armor", "Naval", "Air", "Missile"], definitions[0].Options.Select(option => option.Label));
        Assert.Equal(["Total", "Infantry", "Armor", "Naval", "Air"], definitions[1].Options.Select(option => option.Label));
        Assert.Equal(2, definitions[8].Decimals);
        Assert.All(definitions.Skip(2), definition => Assert.Empty(definition.Options));
    }
}
