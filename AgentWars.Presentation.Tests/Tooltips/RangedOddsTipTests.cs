using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks the opponents and the odds that a legal ranged aim shows.</summary>
/// <remarks>
/// <para>Purpose: Electron lists the opponents on the target and the chance that the shot wipes them, hurts them or costs a unit.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The odds equal the commanders' estimate, and only what the seat sees counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class RangedOddsTipTests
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
    public RangedOddsTipTests(MapFixture maps) => _maps = maps;

    /// <summary>Stages an enemy unit next to seat 1's armor.</summary>
    /// <remarks>
    /// <para>Purpose: A legal ranged aim needs an enemy in range.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the full state with the enemy moved, the shooter, the enemy and the target hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">Who owns the unit that is moved, or null for the enemy's own seat.</param>
    private (GameMap Map, MatchState State, MatchUnit Shooter, MatchUnit Enemy, HexCell Target) Stage(Owner? owner)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        SeatId seat = new(1);
        MatchUnit shooter = state.Units.First(unit => unit.Owner == Owner.Of(seat) && unit.Id.Type == UnitType.Armor);
        MatchUnit enemy = state.Units.First(unit => unit.Owner != Owner.Of(seat) && unit.Id.Type == UnitType.Infantry);
        HexCell target = HexGrid.Disk(shooter.Cell, 1).First(cell => cell != shooter.Cell && map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water && state.Units.All(unit => unit.Cell != cell));
        MatchUnit moved = enemy with { Cell = target, Owner = owner ?? enemy.Owner };
        return (map, state with { Units = [.. state.Units.Where(unit => unit.Id != enemy.Id), moved] }, shooter, moved, target);
    }

    /// <summary>Asks for the tip of a ranged aim as seat 1 sees the match.</summary>
    /// <remarks>
    /// <para>Purpose: Goes through the view, as the client does.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The tip, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="staged">The staged match.</param>
    /// <param name="target">The hex under the pointer.</param>
    private static OrderTip? Aim((GameMap Map, MatchState State, MatchUnit Shooter, MatchUnit Enemy, HexCell Target) staged, HexCell target)
    {
        MatchState planning = PlanningState.From(staged.Map, OpeningMatch.ViewOf(staged.Map, staged.State, 1));
        return OrderTips.Describe(staged.Map, planning, new SeatId(1), new PlanRequest { Selection = [staged.Shooter.Id], Target = target, Mode = AimMode.Ranged });
    }

    /// <summary>A legal aim lists the opponent and the odds of the shot.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows the opponent line first and Kill, Hurt and Loss last.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first line starts with the side name and a colon, and the last line equals the commanders' estimate for the same shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALegalAimNamesTheOpponentAndGivesTheOdds()
    {
        var staged = Stage(null);
        OrderTip? tip = Aim(staged, staged.Target);
        Assert.NotNull(tip);
        Assert.False(tip.Transient);
        string[] lines = tip.Text.PlainText().Split('\n').Where(line => line.Length > 0).ToArray();
        Assert.StartsWith(SideNames.Of(staged.Map, staged.State.Seats[1]) + ": ", lines[0], StringComparison.Ordinal);
        Assert.Contains(UnitLabels.Of(staged.Enemy.Id, staged.Enemy.DisplayOrder), lines[0], StringComparison.Ordinal);
        MatchState planning = PlanningState.From(staged.Map, OpeningMatch.ViewOf(staged.Map, staged.State, 1));
        var odds = new BestOptionsOdds(new ConsultWorkspace(staged.Map, planning, new SeatId(1)));
        Assert.Equal(odds.Resolve("ranged", [staged.Shooter.Id.ToString()], staged.Target), lines[^1]);
    }

    /// <summary>The odds equal the commanders' estimate for a hostile and a Neutral target.</summary>
    /// <remarks>
    /// <para>Purpose: The preview must not compute the odds a second way.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each preview equals the percents of the estimate, whole and rounded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOddsEqualTheEstimateOfTwoShots()
    {
        foreach (Owner? owner in new Owner?[] { null, Owner.Neutral })
        {
            var staged = Stage(owner);
            MatchState planning = PlanningState.From(staged.Map, OpeningMatch.ViewOf(staged.Map, staged.State, 1));
            var workspace = new ConsultWorkspace(staged.Map, planning, new SeatId(1));
            RangedTargetOdds? odds = BestOptionsOdds.Preview(workspace, [staged.Shooter.Id.ToString()], [staged.Enemy.Id.ToString()], staged.Target);
            Assert.NotNull(odds);
            Assert.Equal(new BestOptionsOdds(workspace).Resolve("ranged", [staged.Shooter.Id.ToString()], staged.Target), $"Kill: {odds.KillPercent}%, Hurt: {odds.HurtPercent}%, Loss: {odds.LossPercent}%");
            Assert.Equal([staged.Enemy.Id.ToString()], odds.CountedDefenderIds);
        }
    }

    /// <summary>Neutral units count in the odds and have no line.</summary>
    /// <remarks>
    /// <para>Purpose: Electron leaves Neutral off the opponent lines.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tip holds the odds line and no opponent line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralUnitsCountButAreNotListed()
    {
        var staged = Stage(Owner.Neutral);
        OrderTip? tip = Aim(staged, staged.Target);
        Assert.NotNull(tip);
        string[] lines = tip.Text.PlainText().Split('\n').Where(line => line.Length > 0).ToArray();
        Assert.StartsWith("Kill: ", lines[^1], StringComparison.Ordinal);
        Assert.DoesNotContain(lines, line => line.Contains(UnitLabels.Of(staged.Enemy.Id, staged.Enemy.DisplayOrder), StringComparison.Ordinal));
    }

    /// <summary>An enemy that the seat cannot see changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The tip must not leak what fog hides.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A hex that holds a hidden enemy gives the same tip as the same hex when empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnseenEnemyReadsLikeAnEmptyHex()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        SeatId seat = new(1);
        MatchUnit shooter = state.Units.First(unit => unit.Owner == Owner.Of(seat) && unit.Id.Type == UnitType.Armor);
        MatchUnit enemy = state.Units.First(unit => unit.Owner != Owner.Of(seat));
        HexCell hidden = enemy.Cell;
        MatchState planning = PlanningState.From(map, OpeningMatch.ViewOf(map, state, 1));
        Assert.DoesNotContain(planning.Units, unit => unit.Id == enemy.Id);
        MatchState emptied = OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai);
        emptied = emptied with { Units = [.. emptied.Units.Where(unit => unit.Id != enemy.Id)] };
        MatchState emptyPlanning = PlanningState.From(map, OpeningMatch.ViewOf(map, emptied, 1));
        var request = new PlanRequest { Selection = [shooter.Id], Target = hidden, Mode = AimMode.Ranged };
        Assert.Equal(OrderTips.Describe(map, emptyPlanning, seat, request)?.Text.PlainText(), OrderTips.Describe(map, planning, seat, request)?.Text.PlainText());
    }
}
