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

    private static ReportText? Summary(TurnReport report) => TurnSummary.Build(report, new TurnSummaryContext(Viewer, [Viewer, new SeatId(2)], _ => "Rome", id => "Unit " + id.Ordinal, new Dictionary<HexCell, string> { [default] = "AA" }, _ => null));

    private static string[] Lines(TurnReport report) => Summary(report) is { } text ? [.. text.Sections.SelectMany(section => section.Lines).Select(line => line.Text)] : [];

    private static string[] Section(TurnReport report, string title) => [.. Summary(report)!.Sections.Single(section => section.Title == title).Lines.Select(line => line.Text)];

    private static TurnReport Report() => new(Viewer, new ProductionReport(Viewer, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);

    private static IEnumerable<RepairedUnit> Repairs(int seat, UnitType type, int count) =>
        Enumerable.Range(1, count).Select(number => new RepairedUnit(new UnitId(new SideCode(SeatKind.Human, seat), type, number), Owner.Of(new SeatId(seat)), default, 15));

    private static UnitDamage Hit(int seat, int number) => new(Unit(number), Owner.Of(new SeatId(seat)), default, LossCause.Melee, null);

    /// <summary>Damaged and worn units are listed with their side's losses, and repairs stay in Updates.</summary>
    [Fact]
    public void EachKindHasALineThatCountsUnitsOnce()
    {
        Owner own = Owner.Of(Viewer);
        TurnReport report = Report() with
        {
            Combat = new CombatReport { OwnDamage = [Hit(1, 1), Hit(1, 1), Hit(1, 2), Hit(1, 3)], OwnLosses = [new UnitLoss(Unit(3), own, default, LossCause.Melee, null)] },
            Repaired = [new RepairedUnit(Unit(4), own, default, 15)],
            Weathered = [new WeatherStepLoss(Unit(5), own, default, WeatherState.Snow, 2, 10)],
        };

        Assert.Equal(["Melee attack: Unit 3", "Damaged: Unit 1, Unit 2", "Worn by weather: Unit 5"], Section(report, "Your Losses"));
        Assert.Equal(["1 unit repaired: Unit 4."], Section(report, "Updates"));
    }

    /// <summary>The repaired line names up to three units of a type, and counts a larger type, as the damage and loss lines do.</summary>
    [Theory]
    [InlineData(1, 0, "1 unit repaired: Unit 1.")]
    [InlineData(2, 0, "2 units repaired: Unit 1 and Unit 2.")]
    [InlineData(3, 0, "3 units repaired: Unit 1, Unit 2, and Unit 3.")]
    [InlineData(4, 0, "4 units repaired: 4x Armored.")]
    [InlineData(1, 5, "6 units repaired: Unit 1 and 5x Infantry.")]
    [InlineData(4, 4, "8 units repaired: 4x Armored and 4x Infantry.")]
    public void TheRepairedLineCountsATypeOfMoreThanThree(int armor, int infantry, string expected)
    {
        TurnReport report = Report() with { Repaired = [.. Repairs(1, UnitType.Infantry, infantry), .. Repairs(1, UnitType.Armor, armor)] };

        Assert.Equal([expected], Section(report, "Updates"));
    }

    /// <summary>The named units and the groups of the repaired line carry what the flag and the type picture are drawn from.</summary>
    [Fact]
    public void TheRepairedLineHoldsItsUnitsAndTypes()
    {
        TurnReport report = Report() with { Repaired = [.. Repairs(1, UnitType.Armor, 1), .. Repairs(1, UnitType.Infantry, 4)] };

        ReportRun[] runs = [.. Summary(report)!.Sections.Single().Lines.Single().Runs.Where(run => run.Kind != ReportRunKind.Plain)];

        Assert.Equal([(ReportRunKind.Unit, (UnitType?)UnitType.Armor), (ReportRunKind.Group, UnitType.Infantry)], runs.Select(run => (run.Kind, run.Type)));
        Assert.Equal(Unit(1), runs[0].Unit);
    }

    /// <summary>An observer's merged line counts a type over every side, and two units of one name keep their own IDs.</summary>
    [Fact]
    public void AnObserverGetsOneRepairedLineForEverySide()
    {
        var context = new TurnSummaryContext(null, [Viewer, new SeatId(2)], _ => "Rome", id => "Unit " + id.Ordinal, new Dictionary<HexCell, string>(), _ => null);
        ReportLine Merged(int each) => ObserverTurnSummary.Build([Report() with { Repaired = [.. Repairs(1, UnitType.Armor, each)] }, Report() with { Repaired = [.. Repairs(2, UnitType.Armor, each)] }], context)!.Sections.Single().Lines.Single();

        Assert.Equal("4 units repaired: 4x Armored.", Merged(2).Text);
        Assert.Equal("2 units repaired: Unit 1 and Unit 1.", Merged(1).Text);
        Assert.Equal([1, 2], Merged(1).Runs.Where(run => run.Kind == ReportRunKind.Unit).Select(run => run.Unit!.Value.Side.Number));
    }

    /// <summary>An enemy unit's damage is listed under the enemy's title, also when nothing was destroyed.</summary>
    [Fact]
    public void AnEnemyUnitThatWasHitIsListedUnderItsSide()
    {
        TurnReport report = Report() with { Combat = new CombatReport { EnemyDamage = [Hit(2, 7)] } };

        Assert.Equal(["Damaged: Unit 7"], Section(report, "Rome Losses"));
        Assert.Single(Summary(report)!.Sections);
    }

    /// <summary>A unit that was damaged and then lost is listed only with the losses.</summary>
    [Fact]
    public void ADamagedUnitThatWasLostIsOnlyALoss()
    {
        TurnReport report = Report() with { Combat = new CombatReport { OwnDamage = [Hit(1, 1)], OwnLosses = [new UnitLoss(Unit(1), Owner.Of(Viewer), default, LossCause.Melee, null)] } };

        Assert.Equal(["Melee attack: Unit 1"], Lines(report));
    }

    /// <summary>A report with nothing of the kind says nothing new.</summary>
    [Fact]
    public void AReportWithoutStepLossesHasNoSuchLine() =>
        Assert.DoesNotContain(Lines(Report()), line => line.Contains("Damaged", StringComparison.Ordinal) || line.Contains("repaired", StringComparison.Ordinal) || line.Contains("weather", StringComparison.Ordinal));
}
