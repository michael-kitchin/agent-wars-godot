using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Tests the report lines of damaged, repaired and worn units.</summary>
/// <remarks>
/// <para>Purpose: Each unit counts once, and a unit that was lost is left to the losses.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No new line when the report's lists are empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepLossSummaryTests
{
    private static readonly SeatId Viewer = new(1);

    private static UnitId Unit(int number) => new(new SideCode(SeatKind.Human, 1), UnitType.Armor, number);

    private static string[] Lines(TurnReport report)
    {
        var context = new TurnSummaryContext(Viewer, [Viewer, new SeatId(2)], _ => "Side", id => "Unit " + id.Ordinal, new Dictionary<HexCell, string> { [default] = "AA" }, _ => null);
        return TurnSummary.Build(report, context) is { } text ? [.. text.Sections.SelectMany(section => section.Lines).Select(line => string.Concat(line.Runs.Select(run => run.Text)))] : [];
    }

    private static TurnReport Report() => new(Viewer, new ProductionReport(Viewer, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);

    /// <summary>Damaged, repaired and worn units each get one line.</summary>
    [Fact]
    public void EachKindHasALineThatCountsUnitsOnce()
    {
        Owner own = Owner.Of(Viewer);
        UnitDamage Hit(int number) => new(Unit(number), own, default, LossCause.Melee, null);
        TurnReport report = Report() with
        {
            Combat = new CombatReport { OwnDamage = [Hit(1), Hit(1), Hit(2), Hit(3)], OwnLosses = [new UnitLoss(Unit(3), own, default, LossCause.Melee, null)] },
            Repaired = [new RepairedUnit(Unit(4), own, default, 15)],
            Weathered = [new WeatherStepLoss(Unit(5), own, default, WeatherState.Snow, 2, 10)],
        };

        string[] lines = Lines(report);

        Assert.Contains("2 units damaged: Unit 1 and Unit 2.", lines);
        Assert.Contains("1 unit repaired: Unit 4.", lines);
        Assert.Contains("1 unit worn by weather: Unit 5.", lines);
    }

    /// <summary>A report with nothing of the kind says nothing new.</summary>
    [Fact]
    public void AReportWithoutStepLossesHasNoSuchLine() =>
        Assert.DoesNotContain(Lines(Report()), line => line.Contains("damaged", StringComparison.Ordinal) || line.Contains("repaired", StringComparison.Ordinal) || line.Contains("weather", StringComparison.Ordinal));
}
