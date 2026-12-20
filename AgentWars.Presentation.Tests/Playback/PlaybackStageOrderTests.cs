using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests that the timeline keeps the reference's order of stages.</summary>
/// <remarks>
/// <para>Purpose: Missiles fly with the air strikes, the ranged stages also play for other fights, and sight lines open a recorded turn. Every number below is worked out by hand from the stage table of <c>doc/ux/resolution-playback.md</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PlaybackStageOrderTests
{
    /// <summary>The start hex.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The middle hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>The end hex.</summary>
    private static readonly HexCell C = HexCell.Parse("83194bfffffffff");

    /// <summary>The viewer.</summary>
    private static readonly SeatId Me = new(1);

    /// <summary>The owner that is the viewer.</summary>
    private static readonly Owner Mine = Owner.Of(Me);

    /// <summary>The enemy.</summary>
    private static readonly Owner Enemy = Owner.Of(new SeatId(2));

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public PlaybackStageOrderTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds a board of every side from seen units.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test describe the board before and after by hand.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board with no fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    private MapBoard Board(params SeenUnit[] units)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Own = view.Own with { Units = [] }, OtherUnits = [.. units] }, Me);
    }

    /// <summary>Makes a die.</summary>
    /// <remarks>
    /// <para>Purpose: Dice give a stage its marks and its chips.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A die rolled on a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="cell">The hex.</param>
    private static DieRoll Die(DieRollKind kind, HexCell cell) => new() { Kind = kind, Owner = Mine, Unit = UnitType.Armor, Defense = null, Threshold = 3, Face = 2, Cell = cell };

    /// <summary>Makes an enemy unit.</summary>
    /// <remarks>
    /// <para>Purpose: The units that the losses name.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A seen unit of seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    /// <param name="ordinal">The number.</param>
    /// <param name="cell">The hex.</param>
    private static SeenUnit Enemy2(UnitType type, int ordinal, HexCell cell) => new(new UnitId(new SideCode(SeatKind.Ai, 2), type, ordinal), Enemy, cell, ordinal);

    /// <summary>A launch and a strike share one outbound stage.</summary>
    /// <remarks>
    /// <para>Purpose: The reference flies missiles with the air strikes, so the turn is 1,500 ms shorter than with a stage of its own. Outbound 0 to 1,500, air combat to 3,000, return to 4,500. The old total was 6,000.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A total of 4,500 and both lines grow together in the first stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchAndAStrikeShareTheOutboundStage()
    {
        UnitId bomber = new(new SideCode(SeatKind.Ai, 1), UnitType.Air, 1);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(bomber, Mine, A, B, true, [])],
            Launches = [new PlaybackLaunch(Mine, A, C)],
            AirDice = [Die(DieRollKind.AntiAir, B)],
        };
        var phase = new PlaybackPhase(playback);
        Assert.Equal((0d, 1500d, 3000d, 4500d), (phase.AirOutboundStart, phase.AirCombatStart, phase.AirReturnStart, phase.TotalMs));
        var script = PlaybackScript.Create(Board(), Board(), playback);
        PlaybackLine[] outbound = [.. script.At(750).Lines];
        Assert.Equal([PlaybackLineKind.Launch, PlaybackLineKind.Outbound], outbound.Select(line => line.Kind).Order());
        Assert.All(outbound, line => Assert.Equal(0.5, line.Progress));
        PlaybackMark[] marks = [.. script.At(2000).Marks];
        Assert.Contains(new PlaybackMark(B, PlaybackMarkKind.Combat), marks);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), marks);
    }

    /// <summary>A launch alone has a line, a mark at its target and no return.</summary>
    /// <remarks>
    /// <para>Purpose: Outbound 0 to 1,500 and air combat 1,500 to 3,000. Missiles never return.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line grows in the first stage, the mark shows in the second, and nothing shows at 3,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchAloneHasALineAMarkAndNoReturn()
    {
        var playback = new TurnPlayback(1) { Launches = [new PlaybackLaunch(Mine, A, C)] };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        Assert.Equal(3000, script.TotalMs);
        PlaybackLine line = Assert.Single(script.At(750).Lines);
        Assert.Equal((PlaybackLineKind.Launch, 0.5), (line.Kind, line.Progress));
        Assert.Empty(script.At(750).Marks);
        Assert.Empty(script.At(1500).Lines);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), script.At(1500).Marks);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), script.At(2999).Marks);
        Assert.Empty(script.At(3000).Marks);
    }

    /// <summary>A launched missile flies to its target, stands there through the strike and is gone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference moves the missile's own icon along its line, so it must not stay on the hex it left.</para>
    /// <para>When to use: On every test run.</para>
    /// <para>Expected outcome: Of three missiles in one hex the launching side's first flies: halfway at 750 ms, on the target from 1,500 to 3,000 ms, where this strike without losses ends, then gone. The launching side's other missile and another side's missile keep their place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchedMissileFliesToItsTargetAndIsGone()
    {
        SeenUnit flown = Enemy2(UnitType.Missile, 1, A);
        SeenUnit kept = Enemy2(UnitType.Missile, 2, A);
        SeenUnit other = Enemy2(UnitType.Missile, 3, A) with { Owner = Mine };
        var playback = new TurnPlayback(1) { Launches = [new PlaybackLaunch(Enemy, A, C)] };
        var script = PlaybackScript.Create(Board(flown, kept, other), Board(kept), playback);
        PlaybackUnit flying = Assert.Single(script.At(750).Movers);
        Assert.Equal((flown.Id, A, C, 0.5), (flying.Unit.Id, flying.Path[0], flying.Path[^1], flying.Along));
        Assert.Equal(2, Assert.Single(script.At(750).Piles).Units.Length);
        Assert.Equal(flown.Id, Assert.Single(script.At(1500).Piles.Single(pile => pile.Cell == C).Units).Id);
        Assert.Contains(script.At(2999).Piles, pile => pile.Cell == C);
        Assert.DoesNotContain(script.At(3000).Piles, pile => pile.Cell == C);
    }

    /// <summary>A script names its lines and marks ahead, and keeps its piles while nothing at rest changes.</summary>
    /// <remarks>
    /// <para>Purpose: The map builds lines before their stage and skips piles that are the same array. Either going wrong brings back the stutter, and a missing line would be built late.</para>
    /// <para>When to use: On every test run.</para>
    /// <para>Expected outcome: Every line and mark of every moment is in the lists, and none else. Two moments of one stage share their piles, and the stage in which the missile is at its target has others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AScriptNamesItsLinesAheadAndKeepsItsPiles()
    {
        SeenUnit missile = Enemy2(UnitType.Missile, 1, A);
        SeenUnit other = Enemy2(UnitType.Armor, 2, B);
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Enemy, A, C)],
            Shots = [new PlaybackShot(Mine, B, A, false), new PlaybackShot(Mine, null, C, false)],
        };
        var script = PlaybackScript.Create(Board(missile, other), Board(other), playback);
        PlaybackMoment[] moments = [.. Enumerable.Range(0, (int)(script.TotalMs / 50)).Select(step => script.At(step * 50))];
        Assert.Equal(moments.SelectMany(moment => moment.Lines).Select(line => line with { Progress = 0.0 }).Distinct(), script.Lines);
        Assert.Equal(moments.SelectMany(moment => moment.Marks).Distinct(), script.Marks);
        Assert.Equal(2, script.Lines.Length);
        Assert.True(script.At(300).Piles == script.At(900).Piles);
        Assert.False(script.At(900).Piles == script.At(1600).Piles);
    }

    /// <summary>A launch with no known start has no outbound stage.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing hints at the launcher, so the turn starts with the mark at the target for 1,500 ms.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A total of 1,500, no line and the mark at time 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchWithoutAStartBeginsWithItsMark()
    {
        var playback = new TurnPlayback(1) { Launches = [new PlaybackLaunch(Enemy, null, C)] };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        Assert.Equal(1500, script.TotalMs);
        PlaybackMoment first = script.At(0);
        Assert.Empty(first.Lines);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), first.Marks);
    }

    /// <summary>A based air unit that a missile destroys stands until the air casualties end.</summary>
    /// <remarks>
    /// <para>Purpose: Outbound 0 to 1,500, air combat to 3,000 and air casualties to 4,500, where the loss ends. The loss mark shows in the casualty stage.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit is drawn at 4,499 and not at 4,500, and its loss mark shows from 3,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileVictimStandsUntilTheAirCasualtiesEnd()
    {
        SeenUnit victim = Enemy2(UnitType.Air, 5, A);
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Mine, B, A)],
            Losses = [new PlaybackLoss(PlaybackStage.Missiles, victim.Id, Enemy, A)],
        };
        var script = PlaybackScript.Create(Board(victim), Board(), playback);
        Assert.Equal(4500 + (WreckMotion.Seconds * 1000.0), script.TotalMs);
        Assert.Contains(script.At(4499).Piles.SelectMany(pile => pile.Units), unit => unit.Id == victim.Id);
        Assert.DoesNotContain(script.At(4500).Piles.SelectMany(pile => pile.Units), unit => unit.Id == victim.Id);
        Assert.DoesNotContain(new PlaybackMark(A, PlaybackMarkKind.Loss), script.At(2999).Marks);
        Assert.Contains(new PlaybackMark(A, PlaybackMarkKind.Loss), script.At(3000).Marks);
        Assert.Equal(1500, new PlaybackPhase(playback).LossEnd(PlaybackStage.Missiles) - new PlaybackPhase(playback).AirCasualtyStart);
    }

    /// <summary>A turn with only melee plays no ranged combat stage, and its hexes are marked in the melee stage only.</summary>
    /// <remarks>
    /// <para>Purpose: The reference played an empty ranged combat stage and marked the melee hexes in it (<c>rangedCombatHexes ?? combatHexes</c>), which added 1.5 seconds. The port leaves it out: melee combat 0 to 1,500.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Stages that total 1,500 (the dice chips fade later) and the mark at 0 and 1,499 but not at 1,500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeleeAloneMarksItsHexesInTheMeleeStageOnly()
    {
        var playback = new TurnPlayback(1) { MeleeDice = [Die(DieRollKind.Melee, B)] };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        Assert.Equal(1500, new PlaybackPhase(playback).TotalMs);
        var mark = new PlaybackMark(B, PlaybackMarkKind.Combat);
        Assert.Contains(mark, script.At(0).Marks);
        Assert.Contains(mark, script.At(1499).Marks);
        Assert.DoesNotContain(mark, script.At(1500).Marks);
    }

    /// <summary>A melee loss plays no ranged casualty stage.</summary>
    /// <remarks>
    /// <para>Purpose: Melee combat 0 to 1,500 and melee casualties to 3,000. The reference also played the ranged casualty stage and marked the loss in it, which the port leaves out. An air loss alone has no ranged casualty stage either.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A total of 3,000, and the loss mark at 1,500 to 3,000 only. An air loss alone leaves the ranged casualty stage no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMeleeLossPlaysNoRangedCasualtyStage()
    {
        SeenUnit victim = Enemy2(UnitType.Infantry, 5, B);
        var playback = new TurnPlayback(1)
        {
            MeleeDice = [Die(DieRollKind.Melee, B)],
            Losses = [new PlaybackLoss(PlaybackStage.Melee, victim.Id, Enemy, B)],
        };
        var script = PlaybackScript.Create(Board(victim), Board(), playback);
        Assert.Equal(3000, new PlaybackPhase(playback).TotalMs);
        var loss = new PlaybackMark(B, PlaybackMarkKind.Loss);
        Assert.DoesNotContain(loss, script.At(1499).Marks);
        Assert.Contains(loss, script.At(1500).Marks);
        Assert.Contains(loss, script.At(2999).Marks);
        Assert.DoesNotContain(loss, script.At(3000).Marks);
        Assert.Contains(script.At(2999).Piles.SelectMany(pile => pile.Units), unit => unit.Id == victim.Id);

        var air = new TurnPlayback(1) { Losses = [new PlaybackLoss(PlaybackStage.Air, victim.Id, Enemy, B)] };
        var airPhase = new PlaybackPhase(air);
        Assert.Equal(airPhase.RangedCasualtyStart, airPhase.MovementStart);
    }

    /// <summary>With ranged fire and a ranged loss nothing is marked early.</summary>
    /// <remarks>
    /// <para>Purpose: The ranged stages show ranged fire and ranged losses only. A shot at B and a ranged loss at B, with melee dice and a melee loss at C: ranged combat 0 to 1,500, ranged casualties to 3,000, melee combat to 4,500 and melee casualties to 6,000.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only B is marked in the ranged stages, and C only from 3,000 on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedFireAndLossesMarkNothingEarly()
    {
        SeenUnit shot = Enemy2(UnitType.Infantry, 5, B);
        SeenUnit melee = Enemy2(UnitType.Infantry, 6, C);
        var playback = new TurnPlayback(1)
        {
            Shots = [new PlaybackShot(Mine, A, B, false)],
            MeleeDice = [Die(DieRollKind.Melee, C)],
            Losses = [new PlaybackLoss(PlaybackStage.Ranged, shot.Id, Enemy, B), new PlaybackLoss(PlaybackStage.Melee, melee.Id, Enemy, C)],
        };
        var script = PlaybackScript.Create(Board(shot, melee), Board(), playback);
        Assert.Equal(6000, new PlaybackPhase(playback).TotalMs);
        foreach (double time in new[] { 500d, 1500d, 2999d })
        {
            Assert.DoesNotContain(script.At(time).Marks, mark => mark.Cell == C);
        }

        Assert.Contains(new PlaybackMark(B, PlaybackMarkKind.Loss), script.At(2000).Marks);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), script.At(3000).Marks);
    }

    /// <summary>A turn with only sight lines lasts one stage.</summary>
    /// <remarks>
    /// <para>Purpose: The sight line stage is the first stage and has a length of its own.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Content, 1,500 ms, and a sight time inside the stage only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightLinesAloneLastOneStage()
    {
        var extras = new PlaybackExtras([new SightBeam(Me, A, B, true)], []);
        var script = PlaybackScript.Create(Board(), Board(), new TurnPlayback(1), extras);
        Assert.True(script.HasContent);
        Assert.Equal(1500, script.TotalMs);
        Assert.Equal(100, script.At(100).SightMs);
        Assert.Null(script.At(1500).SightMs);
    }

    /// <summary>Sight lines push every other stage back and keep units and launches still.</summary>
    /// <remarks>
    /// <para>Purpose: Sight 0 to 1,500, then movement 1,500 to 3,000 and nothing before. The launch with a known start would otherwise fly in the first stage: outbound 1,500 to 3,000.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit stands on its start until 1,500, no launch line shows while the sight lines do, and the launch line grows from 1,500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightLinesShiftTheOtherStages()
    {
        SeenUnit walker = Enemy2(UnitType.Infantry, 5, A);
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Mine, A, C)],
            Moves = [new PlaybackMove(walker.Id, Enemy, A, B, [A, B])],
        };
        var extras = new PlaybackExtras([new SightBeam(Me, A, B, false)], []);
        var script = PlaybackScript.Create(Board(walker), Board(walker with { Cell = B }), playback, extras);
        Assert.Equal(1500 + 3000 + 1500, script.TotalMs);
        Assert.Empty(script.At(750).Lines);
        Assert.Equal(PlaybackLineKind.Launch, Assert.Single(script.At(1500 + 750).Lines).Kind);
        Assert.Equal(A, Assert.Single(script.At(100).Piles.SelectMany(pile => pile.Units)).Cell);
        Assert.Equal(A, Assert.Single(script.At(4499).Piles.SelectMany(pile => pile.Units)).Cell);
        Assert.Equal(0.5, Assert.Single(script.At(4500 + 750).Movers).Along, 6);
    }

    /// <summary>Lost hexes alone give a melee combat stage.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes that a person lost without a fight are marked in the melee combat stage, which then has a length.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A total of 1,500 and a combat mark at the lost hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LostHexesAloneGiveAMeleeCombatStage()
    {
        var script = PlaybackScript.Create(Board(), Board(), new TurnPlayback(1), new PlaybackExtras([], [B]));
        Assert.Equal(1500, script.TotalMs);
        Assert.Contains(new PlaybackMark(B, PlaybackMarkKind.Combat), script.At(0).Marks);
        Assert.Null(script.At(0).SightMs);
    }
}
