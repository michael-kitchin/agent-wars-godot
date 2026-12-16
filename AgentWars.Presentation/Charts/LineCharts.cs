using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Core.Statistics;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Charts;

/// <summary>The rules of the nine line charts.</summary>
/// <remarks>
/// <para>Purpose: Ports lineChartData, chartTooltip and LINE_CHART_DEFINITIONS of the reference. It decides each chart's title, dropdown and series, and prints the tooltip, so Godot only draws.</para>
/// <para>When to use: By the charts dialog and its legend.</para>
/// <para>Expected outcome: Pure functions of a snapshot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LineCharts
{
    /// <summary>The unit types of the built units chart's dropdown, in its order.</summary>
    /// <remarks>
    /// <para>Purpose: Lists every type a side can build, missiles included.</para>
    /// <para>When to use: For the built units chart's options and its count of one type.</para>
    /// <para>Expected outcome: Infantry, armor, naval, air and missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] BuiltTypes = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The unit types of the mercenary units chart's dropdown, in its order.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out missiles, which no mercenary can be.</para>
    /// <para>When to use: For the mercenary units chart's options and its count of one type.</para>
    /// <para>Expected outcome: Infantry, armor, naval and air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] MercenaryTypes = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air];

    /// <summary>The nine charts, in the order of the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Titles, dropdowns and decimals in one list.</para>
    /// <para>When to use: By the dialog, to build its blocks.</para>
    /// <para>Expected outcome: Nine definitions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<LineChartDefinition> Definitions { get; } =
    [
        new(LineChartKind.BuiltUnits, "Built units", Options(BuiltTypes), 0),
        new(LineChartKind.MercenaryUnits, "Mercenary units", Options(MercenaryTypes), 0),
        new(LineChartKind.Hexes, "Hexes held", [], 0),
        new(LineChartKind.Production, "Production per turn", [], 0),
        new(LineChartKind.StoredPoints, "Stored production points", [], 0),
        new(LineChartKind.Treasury, "Credits", [], 0),
        new(LineChartKind.Upkeep, "Upkeep per turn", [], 0),
        new(LineChartKind.UnitsLost, "Units lost per turn", [], 0),
        new(LineChartKind.ModelCost, "Model cost so far (USD)", [], 2),
    ];

    /// <summary>The sides that the line charts and the legend draw.</summary>
    /// <remarks>
    /// <para>Purpose: A side with no record at all, which is another human's side during a match, is left out entirely.</para>
    /// <para>When to use: By the legend and by <see cref="Data"/>.</para>
    /// <para>Expected outcome: The seats that have a record in some turn, in side order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>The seats.</returns>
    public static ImmutableArray<ChartSeat> Sides(ChartsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        HashSet<SeatId> recorded = [.. snapshot.Turns.SelectMany(turn => turn.Sides).Select(side => side.Seat)];
        return [.. snapshot.Seats.Where(seat => recorded.Contains(seat.Seat)).OrderBy(seat => seat.Seat.Number)];
    }

    /// <summary>Builds the data of one chart.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each side's value at each turn. Model cost lists AI sides only.</para>
    /// <para>When to use: Each time the chart draws.</para>
    /// <para>Expected outcome: A null value for a turn with no record of the side, and for a loss that is not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="kind">The chart.</param>
    /// <param name="type">The unit type that a units chart shows, or null for the total.</param>
    /// <returns>The data.</returns>
    public static LineChartData Data(ChartsSnapshot snapshot, LineChartKind kind, UnitType? type)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new LineChartData(
            [.. snapshot.Turns.Select(turn => turn.TurnNumber)],
            [
                .. Sides(snapshot)
                    .Where(seat => kind != LineChartKind.ModelCost || seat.IsAi)
                    .Select(seat => new LineSeries(seat.Seat, [.. snapshot.Turns.Select(turn => turn.Sides.FirstOrDefault(side => side.Seat == seat.Seat) is { } side ? Value(side, kind, type) : null)])),
            ]);
    }

    /// <summary>Prints the tooltip of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: "Turn n", one line for each side with its value or "no data", and a total of the values that exist. Cost prints two decimals and the other charts whole numbers, with the invariant culture.</para>
    /// <para>When to use: When the pointer is over a recorded turn.</para>
    /// <para>Expected outcome: The heading, the lines and the total.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="data">The chart's data.</param>
    /// <param name="index">The index of the turn.</param>
    /// <param name="nameOf">Names a side.</param>
    /// <param name="decimals">The decimals of the numbers.</param>
    /// <returns>The tooltip text.</returns>
    public static ChartTooltipText Tooltip(LineChartData data, int index, Func<SeatId, string> nameOf, int decimals)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(nameOf);
        string format = "F" + decimals.ToString(CultureInfo.InvariantCulture);
        (SeatId Seat, double? Value)[] values = [.. data.Series.Select(series => (series.Seat, series.Values.Length > index ? series.Values[index] : null))];
        double sum = values.Sum(entry => entry.Value ?? 0);
        return new ChartTooltipText(
            string.Create(CultureInfo.InvariantCulture, $"Turn {data.Turns[index]}"),
            [.. values.Select(entry => string.Create(CultureInfo.InvariantCulture, $"{nameOf(entry.Seat)}: {(entry.Value is { } value ? value.ToString(format, CultureInfo.InvariantCulture) : "no data")}"))],
            "Total: " + sum.ToString(format, CultureInfo.InvariantCulture));
    }

    /// <summary>Reads one side's value for a chart.</summary>
    /// <remarks>
    /// <para>Purpose: The one switch over the charts.</para>
    /// <para>When to use: By <see cref="Data"/>.</para>
    /// <para>Expected outcome: The number, or null for losses that are not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static double? Value(SideStatistics side, LineChartKind kind, UnitType? type) => kind switch
    {
        LineChartKind.BuiltUnits => Count(side.BuiltUnits, type, BuiltTypes),
        LineChartKind.MercenaryUnits => Count(side.MercenaryUnits, type, MercenaryTypes),
        LineChartKind.Hexes => side.Hexes,
        LineChartKind.Production => side.ProductionPerTurn,
        LineChartKind.StoredPoints => side.StoredPoints,
        LineChartKind.Treasury => side.Treasury,
        LineChartKind.Upkeep => side.UpkeepPerTurn,
        LineChartKind.UnitsLost => side.UnitsLost,
        _ => side.CostUsd,
    };

    /// <summary>Counts units of one type, or of the types a chart lists.</summary>
    /// <remarks>
    /// <para>Purpose: The total of a mercenary chart leaves out missiles, as the reference's does.</para>
    /// <para>When to use: By <see cref="Value"/>.</para>
    /// <para>Expected outcome: The count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static double Count(UnitTally tally, UnitType? type, UnitType[] listed)
    {
        double Of(UnitType unit) => unit switch
        {
            UnitType.Infantry => tally.Infantry,
            UnitType.Armor => tally.Armor,
            UnitType.Naval => tally.Naval,
            UnitType.Air => tally.Air,
            _ => tally.Missile,
        };
        return type is { } one ? Of(one) : listed.Sum(Of);
    }

    /// <summary>Makes the dropdown choices of a units chart.</summary>
    /// <remarks>
    /// <para>Purpose: "Total" and then each type with a capital letter.</para>
    /// <para>When to use: When the definitions are built.</para>
    /// <para>Expected outcome: One choice more than there are types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<ChartSelectorOption> Options(UnitType[] types) =>
        [new ChartSelectorOption("Total", null), .. types.Select(type => new ChartSelectorOption(type.ToString(), type))];
}

/// <summary>The text of a chart's tooltip.</summary>
/// <remarks>
/// <para>Purpose: Keeps the words out of Godot.</para>
/// <para>When to use: Built by <see cref="LineCharts.Tooltip"/>.</para>
/// <para>Expected outcome: A heading, one line for each side and a total.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The turn.</param>
/// <param name="Lines">One line for each side.</param>
/// <param name="Total">The total of the values that exist.</param>
public sealed record ChartTooltipText(string Heading, ImmutableArray<string> Lines, string Total);
