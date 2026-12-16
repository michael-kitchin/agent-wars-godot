using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Charts;

/// <summary>One side's values on a line chart.</summary>
/// <remarks>
/// <para>Purpose: A value is null where the side has no record or no value, which the chart draws as a gap.</para>
/// <para>When to use: In <see cref="LineChartData.Series"/>.</para>
/// <para>Expected outcome: One value for each turn of the chart.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The side.</param>
/// <param name="Values">The value at each turn, or null.</param>
public sealed record LineSeries(SeatId Seat, ImmutableArray<double?> Values);

/// <summary>The data of one line chart.</summary>
/// <remarks>
/// <para>Purpose: The turns and the series that the chart draws.</para>
/// <para>When to use: Built by <see cref="LineCharts.Data"/>.</para>
/// <para>Expected outcome: Every series has one value for each turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turns">The recorded turns in order.</param>
/// <param name="Series">One series for each line-chart side, in side order.</param>
public sealed record LineChartData(ImmutableArray<int> Turns, ImmutableArray<LineSeries> Series);

/// <summary>One choice of a chart's dropdown.</summary>
/// <remarks>
/// <para>Purpose: A chart of units can show the total or one type.</para>
/// <para>When to use: In <see cref="LineChartDefinition.Options"/>.</para>
/// <para>Expected outcome: A label and a type, or null for the total.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The text of the choice.</param>
/// <param name="Type">The unit type, or null for the total.</param>
public sealed record ChartSelectorOption(string Label, UnitType? Type);

/// <summary>What a line chart is called and how it prints its numbers.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's LINE_CHART_DEFINITIONS.</para>
/// <para>When to use: By the dialog, for each chart.</para>
/// <para>Expected outcome: A title, the choices of the dropdown (none for most charts) and the decimals of the numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The chart.</param>
/// <param name="Title">The title.</param>
/// <param name="Options">The dropdown's choices, empty for no dropdown.</param>
/// <param name="Decimals">The decimals of the numbers in a tooltip.</param>
public sealed record LineChartDefinition(LineChartKind Kind, string Title, ImmutableArray<ChartSelectorOption> Options, int Decimals);
