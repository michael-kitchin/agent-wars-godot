using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the totals that the top bar and the Build tab share.</summary>
/// <remarks>
/// <para>Purpose: The two places must show the same numbers.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Production matches the top bar, and fielded leaves mercenaries out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SideTotalsTests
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
    public SideTotalsTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a match and takes seat 1's view.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs a real view.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map and the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        return (map, OpeningMatch.ViewOf(map, opening, 1));
    }

    /// <summary>Production equals the top bar's number.</summary>
    /// <remarks>
    /// <para>Purpose: One sum for both places.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The readout's text holds the helper's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProductionMatchesTheTopBarReadout()
    {
        (GameMap map, MatchView view) = Start();
        int production = SideTotals.Production(map, view, new HashSet<SeatId> { new(1) });
        TopBarReadout readout = TopBarReadouts.Create(map, view, new SeatId(1))[0];
        Assert.True(production > 0);
        Assert.Equal(production, int.Parse(readout.Value.Replace("⚒︎", string.Empty).Replace(",", string.Empty), System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Fielded counts infantry and leaves a mercenary out.</summary>
    /// <remarks>
    /// <para>Purpose: Mercenaries do not count against the caps.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Adding a mercenary infantry unit leaves the count as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FieldedLeavesAMercenaryOut()
    {
        (_, MatchView view) = Start();
        int infantry = SideTotals.Fielded(view, UnitType.Infantry);
        Assert.True(infantry > 0);
        OwnUnit template = view.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry);
        OwnUnit merc = template with { Id = new UnitId(template.Id.Side, template.Id.Type, 999), IsMercenary = true };
        MatchView hired = view with { Own = view.Own with { Units = view.Own.Units.Add(merc) } };
        Assert.Equal(infantry, SideTotals.Fielded(hired, UnitType.Infantry));
        OwnUnit own = template with { Id = new UnitId(template.Id.Side, template.Id.Type, 998) };
        Assert.Equal(infantry + 1, SideTotals.Fielded(view with { Own = view.Own with { Units = view.Own.Units.Add(own) } }, UnitType.Infantry));
    }

    /// <summary>Reserved sums the hire orders.</summary>
    /// <remarks>
    /// <para>Purpose: The credits set aside for hires.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sum of both orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReservedSumsTwoHireOrders()
    {
        (_, MatchView view) = Start();
        HireOrder first = new(1, HireKind.Raise, view.Own.Units[0].Cell, UnitType.Infantry, 1, 30, null);
        HireOrder second = first with { Number = 2, ReservedCredits = 45 };
        MatchView hiring = view with { Own = view.Own with { HireOrders = [first, second] } };
        Assert.Equal(75, SideTotals.Reserved(hiring));
        Assert.Equal(0, SideTotals.Reserved(view with { Own = view.Own with { HireOrders = ImmutableArray<HireOrder>.Empty } }));
    }
}
