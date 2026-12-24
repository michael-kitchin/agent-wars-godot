using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests the line that an aim draws while the pointer rests on a hex.</summary>
/// <remarks>
/// <para>Purpose: A legal aim shows a crimson arrow from each shooting hex, an illegal one shows an X with the reason, and the arrows follow the stroke of the queued order of the same kind.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class AimRoutesTests(MapFixture maps)
{
    /// <summary>Starts a match with an armor unit moved next to an enemy unit.</summary>
    /// <remarks>
    /// <para>Purpose: A shot at an adjacent enemy is legal, and a shot at an empty hex is not.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The map, the planning state, the seat's view, the shooter and the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchState Planning, MatchView View, MatchUnit Shooter, MatchUnit Target) Close()
    {
        GameMap map = maps.Map("western_europe");
        MatchState truth = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, truth, 1);
        MatchUnit shooter = truth.Units.First(unit => unit.Owner == Owner.Of(view.Seat) && unit.Type == UnitType.Armor);
        MatchUnit target = truth.Units.First(unit => unit.Owner != Owner.Of(view.Seat));
        MatchUnit moved = shooter with { Cell = HexGrid.Disk(target.Cell, 1).First(cell => cell != target.Cell && map.Hexes.ContainsKey(cell)) };
        MatchState close = truth with { Units = [.. truth.Units.Select(unit => unit.Id == shooter.Id ? moved : unit)] };
        MatchView closeView = OpeningMatch.ViewOf(map, close, 1);
        return (map, PlanningState.From(map, closeView), closeView, moved, target);
    }

    /// <summary>A legal ranged aim gives one solid crimson arrow from the shooter to the target.</summary>
    [Fact]
    public void ALegalRangedAimGivesOneSolidArrow()
    {
        (GameMap map, MatchState planning, MatchView view, MatchUnit shooter, MatchUnit target) = Close();

        HoverRoute route = AimRoutes.For(map, planning, view.Seat, new PlanRequest { Selection = [shooter.Id], Target = target.Cell, Mode = AimMode.Ranged });

        Assert.Null(route.InvalidAt);
        OrderLineSpec line = Assert.Single(route.Lines);
        Assert.Equal(OrderLineStyle.AttackSolid, line.Style);
        Assert.Equal([shooter.Cell, target.Cell], line.Hexes);
        Assert.True(line.Arrow);
        Assert.True(line.Preview);
        Assert.False(line.Arcs);
    }

    /// <summary>An aim that the planner refuses gives an X with the reason and no arrow.</summary>
    [Fact]
    public void ARefusedAimGivesAnXAndNoArrow()
    {
        (GameMap map, MatchState planning, MatchView view, MatchUnit shooter, _) = Close();
        HexCell empty = map.Hexes.Keys.First(cell => cell != shooter.Cell && !planning.Units.Any(other => other.Cell == cell));

        HoverRoute route = AimRoutes.For(map, planning, view.Seat, new PlanRequest { Selection = [shooter.Id], Target = empty, Mode = AimMode.Ranged });

        Assert.Empty(route.Lines);
        Assert.Equal(empty, route.InvalidAt);
        Assert.False(string.IsNullOrEmpty(route.Refusal));
    }

    /// <summary>With no aim, or with nothing selected, nothing is drawn.</summary>
    [Fact]
    public void NoAimOrNoSelectionShowsNothing()
    {
        (GameMap map, MatchState planning, MatchView view, MatchUnit shooter, MatchUnit target) = Close();

        Assert.Equal(HoverRoute.None, AimRoutes.For(map, planning, view.Seat, new PlanRequest { Selection = [shooter.Id], Target = target.Cell }));
        Assert.Equal(HoverRoute.None, AimRoutes.For(map, planning, view.Seat, new PlanRequest { Selection = [], Target = target.Cell, Mode = AimMode.Ranged }));
    }

    /// <summary>Shooters on one hex share an arrow, a shooter on the target has none, and each kind has the stroke of its queued order.</summary>
    [Fact]
    public void ArrowsSharePerOriginSkipTheTargetAndFollowTheKind()
    {
        HexCell a = HexCell.Parse("831f9dfffffffff");
        HexCell[] ring = [.. HexGrid.Disk(a, 1).Where(cell => cell != a).Take(2)];
        HexCell target = ring[0];
        (HexCell From, HexCell Target)[] shots = [(a, target), (a, target), (ring[1], target), (target, target)];

        Assert.Equal(2, AimRoutes.Arrows(AimMode.Ranged, shots).Length);
        Assert.All(AimRoutes.Arrows(AimMode.Ranged, shots), line => Assert.Equal((OrderLineStyle.AttackSolid, false), (line.Style, line.Arcs)));
        Assert.All(AimRoutes.Arrows(AimMode.Strike, shots), line => Assert.Equal((OrderLineStyle.AttackDashed, true), (line.Style, line.Arcs)));
        Assert.All(AimRoutes.Arrows(AimMode.Drop, shots), line => Assert.Equal((OrderLineStyle.AttackDashed, true), (line.Style, line.Arcs)));
        Assert.All(AimRoutes.Arrows(AimMode.Launch, shots), line => Assert.Equal((OrderLineStyle.AttackDotted, true), (line.Style, line.Arcs)));
    }
}
