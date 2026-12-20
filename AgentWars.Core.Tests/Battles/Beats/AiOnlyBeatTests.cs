using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of one beat between two parties that lead by themselves.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>aiOnlyTacticalBeat.test.ts</c> and the two of <c>aiOnlyTacticalCommit.test.ts</c> that the playback and the loss note cover.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiOnlyBeatTests
{
    /// <summary>The world of the cases, with plains all around.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cells and the two owners.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleWorld World = TwoAiWorld();

    /// <summary>Builds a world with two AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: A beat between two parties is a battle of two AI seats, so both parties march as AI seats do.</para>
    /// <para>When to use: By the world field.</para>
    /// <para>Expected outcome: A world whose two owners are the AI seats 1 and 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static BattleWorld TwoAiWorld()
    {
        (AgentWars.Core.Maps.GameMap map, MatchState state) = AgentWars.Core.Tests.Support.MercenaryFixture.Start(false, AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai);
        return new BattleWorld(map, state, Owner.Of(state.Seats[0].Id), Owner.Of(state.Seats[1].Id), state.Seats[0].Home.Hexes[0]);
    }

    /// <summary>Gives the sub-unit of a real parent.</summary>
    /// <remarks>
    /// <para>Purpose: A beat reads the parents of its sub-units from the state, so each sub-unit belongs to a real unit of its owner.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A land sub-unit of the owner's number-th infantry or armor parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="number">The place of the parent among the owner's land units, from 0.</param>
    /// <param name="cell">The cell.</param>
    private static SubUnit Land(Owner owner, int number, HexCell cell)
    {
        MatchUnit parent = World.State.Units.Where(unit => unit.Owner == owner && unit.Type is UnitType.Infantry or UnitType.Armor).ElementAt(number);
        return new SubUnit(new SubUnitId(parent.Id, 1), owner, parent.Type, cell);
    }

    /// <summary>Builds the start of a beat between the two owners.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withTwoAiBattle</c>: a lead party and an opposing party on plains, with the beat, the quiet streak and the limit of the case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A context whose battle has the two-party shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that is played.</param>
    /// <param name="streak">The quiet streak so far.</param>
    /// <param name="limit">The beat limit, or null for none.</param>
    /// <param name="units">The sub-units.</param>
    private static BattleContext Start(int beat, int streak, int? limit, params SubUnit[] units)
    {
        BattleContext context = World.On(TerrainKind.Plains, 5, units);
        Battle battle = context.Battle with { Parties = new BattleParties(World.Human, World.Ai, BattleShape.TwoParty), Beat = beat, QuietBeatStreak = streak };
        MatchState state = context.State with { Settings = context.State.Settings with { Battles = context.State.Settings.Battles with { BeatLimit = limit } } };
        return context with { Battle = battle, State = state };
    }

    /// <summary>Plays a beat with the drafts of the case.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each case to its orders and its checks.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The result of the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The start of the beat.</param>
    /// <param name="lead">The lead party's draft.</param>
    /// <param name="opposing">The opposing party's draft.</param>
    private static BeatResult Play(BattleContext start, BeatOrders? lead = null, BeatOrders? opposing = null) =>
        AiOnlyBeat.Apply(start, lead, opposing, new SeededRandomSources());

    /// <summary>The cell the given number of steps from the center.</summary>
    /// <remarks>
    /// <para>Purpose: Places the sides apart.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A cell of the ring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The distance.</param>
    private static HexCell Out(int steps) => steps == 0 ? World.Center : FireFixtures.Ring(World, World.Center, steps)[0];

    /// <summary>Finds a one-cell march that the real terrain allows.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>legalStep</c>: a beat reads the map's own terrain, so a neighbor can be water.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A neighbor of the sub-unit that its owner can enter, the nearest to the target when one is given.</para>
    /// <para>Exceptions: Fails the case when no neighbor can be entered.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="toward">The cell to close on, or null for any.</param>
    private static HexCell? LegalStep(SubUnit unit, HexCell? toward = null)
    {
        BattleContext made = Start(1, 0, 30, unit);
        BattleContext context = BattleContext.Of(made.Map, made.State, made.Battle);
        IEnumerable<HexCell> open = FireFixtures.Ring(World, unit.Cell, 1)
            .Where(cell => MovementOutcomes.ForSide(context, new MarchPlanCache(), unit.Owner, new BeatMove(unit.Id, cell)) is { Block: null } outcome && outcome.Applied == cell);
        HexCell[] steps = [.. toward is { } target ? open.OrderBy(cell => HexRange.Distance(cell, target)) : open];
        return steps.Length > 0 ? steps[0] : null;
    }

    /// <summary>Builds a draft that marches one sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>emptyPlan</c> with a movement row.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A draft with one march.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    /// <param name="to">The destination.</param>
    private static BeatOrders March(SubUnitId unit, HexCell to) => BeatOrders.None with { Moves = [new BeatMove(unit, to)] };

    /// <summary>Builds a draft that only sets the exit flag.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>emptyPlan(true)</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A draft that leaves the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BeatOrders Leave() => BeatOrders.None with { ExitBattle = true };

    /// <summary>The two sides' units apart, for the cases that need a quiet field.</summary>
    /// <remarks>
    /// <para>Purpose: A lead and an opposing land sub-unit far apart.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Two sub-units, lead first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SubUnit[] Apart() => [Land(World.Human, 0, Ground.First), Land(World.Ai, 0, Ground.Second)];

    /// <summary>Two cells of dry ground at least four steps apart.</summary>
    /// <remarks>
    /// <para>Purpose: A beat reads the map's own terrain, so the sides stand where a land unit can march.</para>
    /// <para>When to use: By <see cref="Apart"/>.</para>
    /// <para>Expected outcome: Two core cells, each with a neighbor that a land sub-unit can enter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (HexCell First, HexCell Second) Ground = FindGround();

    /// <summary>Finds the two cells of <see cref="Ground"/>.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="Ground"/>.</para>
    /// <para>When to use: By the field.</para>
    /// <para>Expected outcome: The first core cell with a step, and the first such cell four or more steps from it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (HexCell First, HexCell Second) FindGround()
    {
        HexCell[] open = [.. World.Core.Where(cell => LegalStep(Land(World.Human, 0, cell)) is { } step && step != cell)];
        HexCell first = open[0];
        return (first, open.First(cell => HexRange.Distance(first, cell) >= 4));
    }

    /// <summary>Both drafts move their own sub-units in one beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Both sub-units are on their destinations and no end reason is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BothDraftsMoveTheirOwnSubUnitsInOneBeat()
    {
        SubUnit[] units = Apart();
        HexCell leadTo = LegalStep(units[0]) ?? throw new InvalidOperationException("No step");
        HexCell opposingTo = LegalStep(units[1]) ?? throw new InvalidOperationException("No step");
        BeatResult result = Play(Start(1, 0, 30, units), March(units[0].Id, leadTo), March(units[1].Id, opposingTo));
        Assert.Equal(leadTo, result.Battle.SubUnits.First(unit => unit.Id == units[0].Id).Cell);
        Assert.Equal(opposingTo, result.Battle.SubUnits.First(unit => unit.Id == units[1].Id).Cell);
        Assert.Null(result.Battle.EndReason);
    }

    /// <summary>An illegal row is dropped and the other seat still moves.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The lead stays, the opposing sub-unit moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIllegalRowIsDroppedAndTheOtherSeatStillMoves()
    {
        SubUnit[] units = Apart();
        HexCell opposingTo = LegalStep(units[1]) ?? throw new InvalidOperationException("No step");
        var missing = new SubUnitId(new UnitId(units[0].Id.Parent.Side, UnitType.Armor, 900), 1);
        BeatResult result = Play(Start(1, 0, 30, units), March(missing, Out(1)), March(units[1].Id, opposingTo));
        Assert.Equal(opposingTo, result.Battle.SubUnits.First(unit => unit.Id == units[1].Id).Cell);
        Assert.Equal(units[0].Cell, result.Battle.SubUnits.First(unit => unit.Id == units[0].Id).Cell);
    }

    /// <summary>Three quiet beats set quiet and leave the battle in place.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The third beat's end reason is quiet and its streak is 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreeQuietBeatsSetQuiet()
    {
        BattleContext context = Start(1, 0, 30, Apart());
        BeatResult result = Play(context);
        result = Play(context with { Battle = result.Battle, State = result.State });
        Assert.Null(result.Battle.EndReason);
        result = Play(context with { Battle = result.Battle, State = result.State });
        Assert.Equal(BattleEndReason.Quiet, result.Battle.EndReason);
        Assert.Equal(3, result.Battle.QuietBeatStreak);
    }

    /// <summary>Both exit flags end the battle on any beat, and one does not.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's three exit cases.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Exit on the first and the fifth beat with both flags, none with one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BothExitFlagsEndTheBattleOnAnyBeatAndOneDoesNot()
    {
        BeatResult early = Play(Start(1, 0, 30, Apart()), Leave(), Leave());
        Assert.Equal(BattleEndReason.Exit, early.Battle.EndReason);
        Assert.Equal(2, early.Battle.Beat);
        Assert.Null(Play(Start(5, 0, 30, Apart()), Leave(), BeatOrders.None).Battle.EndReason);
        BeatResult fifth = Play(Start(5, 0, 30, Apart()), Leave(), Leave());
        Assert.Equal(BattleEndReason.Exit, fifth.Battle.EndReason);
        Assert.Equal(6, fifth.Battle.Beat);
    }

    /// <summary>A wiped side sets elimination even when both flags are set.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wiped case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The end reason is elimination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWipedSideSetsEliminationEvenWhenBothFlagsAreSet() =>
        Assert.Equal(BattleEndReason.Elimination, Play(Start(5, 0, 30, Apart()[0]), Leave(), Leave()).Battle.EndReason);

    /// <summary>A contested cell returns melee results and dice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's melee case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cell is a melee cell, the dice exist, melee is marked as fought and the streak is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AContestedCellReturnsMeleeResultsAndDice()
    {
        HexCell cell = Out(0);
        BeatResult result = Play(Start(1, 1, 30, Land(World.Human, 0, cell), Land(World.Ai, 0, cell)));
        Assert.Contains(cell, result.Melee.CombatCells);
        Assert.NotEmpty(result.Melee.Dice);
        Assert.True(result.Battle.LastBeatActivity?.MeleeFought);
        Assert.Equal(0, result.Battle.QuietBeatStreak);
    }

    /// <summary>A beat stores what each side fired.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's activity case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The activity names the beat and no shots.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABeatStoresWhatEachSideFired() =>
        Assert.Equal(new BeatActivity(3, 0, 0, false), Play(Start(3, 0, 30, Apart())).Battle.LastBeatActivity);

    /// <summary>A step toward the enemy resets the quiet streak.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's closing case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The streak is 0 and nothing ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStepTowardTheEnemyResetsTheQuietStreak()
    {
        SubUnit[] units = Apart();
        HexCell closer = LegalStep(units[0], units[1].Cell) ?? throw new InvalidOperationException("No step");
        BeatResult result = Play(Start(1, 2, 30, units), March(units[0].Id, closer));
        Assert.Null(result.Battle.EndReason);
        Assert.Equal(0, result.Battle.QuietBeatStreak);
    }

    /// <summary>The beat limit ends the battle only after the beat that reaches it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's limit cases: one beat before, at the limit, unlimited, and no stored limit.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reason is the limit only at the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBeatLimitEndsTheBattleAfterTheBeatThatReachesIt()
    {
        Assert.Null(Play(Start(19, 0, 20, Apart())).Battle.EndReason);
        BeatResult last = Play(Start(20, 0, 20, Apart()));
        Assert.Equal(BattleEndReason.BeatLimit, last.Battle.EndReason);
        Assert.Equal(21, last.Battle.Beat);
        Assert.Null(Play(Start(500, 0, null, Apart())).Battle.EndReason);
        Assert.Null(Play(Start(500, 0, AiOnlyBeatLimit.FromStored(null), Apart())).Battle.EndReason);
    }

    /// <summary>Quiet, exit and a wipe win over the limit on the limit beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's three precedence cases.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Quiet, exit and elimination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void QuietExitAndAWipeWinOnTheLimitBeat()
    {
        Assert.Equal(BattleEndReason.Quiet, Play(Start(20, 2, 20, Apart())).Battle.EndReason);
        Assert.Equal(BattleEndReason.Exit, Play(Start(20, 0, 20, Apart()), Leave(), Leave()).Battle.EndReason);
        Assert.Equal(BattleEndReason.Elimination, Play(Start(20, 0, 20, Apart()[0])).Battle.EndReason);
    }

    /// <summary>An air drop shot down by anti-air is not a quiet beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's last case: the anti-air fire of the defenders counts as activity.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The carrier is lost, the streak is 0, and the battle does not end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirDropShotDownByAntiAirIsNotAQuietBeat()
    {
        MatchUnit air = World.State.Units.First(unit => unit.Owner == World.Human && unit.Type == UnitType.Air);
        SubUnit carrier = new(new SubUnitId(air.Id, 1), World.Human, UnitType.Air, Out(0));
        SubUnit cargo = Land(World.Human, 0, Out(0)) with { EmbarkedOn = carrier.Id };
        HexCell target = Out(3);
        SubUnit[] defenders = [.. Enumerable.Range(0, 12).Select(_ => Land(World.Ai, 0, target)).Select((unit, index) => unit with { Id = new SubUnitId(unit.Id.Parent, index + 1) })];
        BeatOrders drop = BeatOrders.None with { Drops = [new BeatDrop(carrier.Id, target)] };
        BeatResult result = Play(Start(1, 2, 30, [carrier, cargo, Land(World.Human, 1, Out(1)), .. defenders]), drop);
        Assert.DoesNotContain(result.Battle.SubUnits, unit => unit.Id == carrier.Id);
        Assert.Equal(0, result.Battle.QuietBeatStreak);
        Assert.Null(result.Battle.EndReason);
    }

    /// <summary>Resolves a beat of two parties through the seat-list entry.</summary>
    /// <remarks>
    /// <para>Purpose: The commit of the reference cleans both drafts, plays the beat, builds the playback and writes the loss note.</para>
    /// <para>When to use: By the commit cases of this class.</para>
    /// <para>Expected outcome: The attempt, with the state of the start in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The start of the beat.</param>
    /// <param name="lead">The lead seat's draft.</param>
    /// <param name="opposing">The opposing seat's draft.</param>
    private static BeatAttempt Commit(BattleContext start, BeatOrders lead, BeatOrders opposing) =>
        BattleBeat.Resolve(start.Map, start.State with { Battle = start.Battle }, [(World.Human.Seat ?? default, lead), (World.Ai.Seat ?? default, opposing)], new SeededRandomSources());

    /// <summary>A commit plays both seats' marches as moves, lead first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first commit case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One lead move and one opposing move, each on its own sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommitPlaysBothSeatsMarchesAsMovesLeadFirst()
    {
        SubUnit[] units = Apart();
        HexCell leadTo = LegalStep(units[0]) ?? throw new InvalidOperationException("No step");
        HexCell opposingTo = LegalStep(units[1]) ?? throw new InvalidOperationException("No step");
        BattleContext start = Start(1, 0, 30, units);
        BeatAttempt attempt = Commit(start, March(units[0].Id, leadTo), March(units[1].Id, opposingTo));
        BeatPlayback playback = BeatPlayback.Build(start, attempt);
        Assert.Equal([units[0].Id], playback.LeadMoves.Select(move => move.Unit));
        Assert.Equal([units[1].Id], playback.OpposingMoves.Select(move => move.Unit));
        Assert.Equal(leadTo, playback.LeadMoves[0].To);
    }

    /// <summary>A commit returns melee playback, dice and a loss note for a contested cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second commit case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cell and the dice are in the playback, and the note names the beat and the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommitReturnsMeleePlaybackDiceAndALossNoteForAContestedCell()
    {
        HexCell cell = Out(0);
        BattleContext start = Start(1, 0, 30, Land(World.Human, 0, cell), Land(World.Ai, 0, cell));
        BeatAttempt attempt = Commit(start, BeatOrders.None, BeatOrders.None);
        BeatResult result = attempt.Result ?? throw new InvalidOperationException(attempt.Failure);
        BeatPlayback playback = BeatPlayback.Build(start, attempt);
        Assert.Contains(cell, playback.MeleeCombatCells);
        Assert.NotEmpty(playback.MeleeDice);
        BeatLossNote note = BeatLossNote.Capture(result, playback);
        Assert.Equal(start.Battle.Id, note.Battle);
        Assert.Equal(1, note.Beat);
        Assert.Equal(playback.MeleeRemoved.Length, note.Losses.ByOwner.Sum(row => row.Summary.UnitIds().Count()));
    }

    /// <summary>Plays an AI side's air drop whole: the infantry lands when the dice miss, and is lost when they hit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lost every drop of an AI side in its cleaning, so the drop never reached the beat (fixed). This plays the beat from the draft through the cleaning, the drop and the melee.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: With every die at the top the infantry stands free on the target hex, and with every die at the bottom it is not alive there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiSidesAirDropLandsItsInfantryOrIsShotDown()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell target = AgentWars.Core.Tests.Battles.Fire.FireFixtures.Ring(world, origin, 1)[0];
        SubUnitId plane = BattleWorld.Id(UnitType.Air, 1);
        SubUnitId foot = BattleWorld.Id(UnitType.Infantry, 1);
        BattleContext start = AgentWars.Core.Tests.Battles.Fire.FireFixtures.Over(world.With(
            BattleWorld.Sub(world.Ai, UnitType.Air, 1, origin),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, origin, plane),
            BattleWorld.Sub(world.Human, UnitType.Infantry, 11, target)), AgentWars.Core.Tests.Battles.Fire.FireFixtures.Terrain([]));
        BeatOrders draft = BeatOrders.None with { Drops = [new BeatDrop(plane, target)] };

        BeatResult landed = AiOnlyBeat.Apply(start, null, draft, new AgentWars.Core.Tests.Diplomacy.CountingSources(0.99));
        BeatResult shot = AiOnlyBeat.Apply(start, null, draft, new AgentWars.Core.Tests.Diplomacy.CountingSources(0.0));

        SubUnit down = landed.Battle.SubUnits.First(unit => unit.Id == foot);
        Assert.Equal(target, down.Cell);
        Assert.Null(down.EmbarkedOn);
        Assert.DoesNotContain(shot.Battle.SubUnits, unit => unit.Id == foot && unit.Cell == target);
    }

    /// <summary>Plays an AI side's ferry whole: the air unit arrives at the other airport and takes no automatic strike.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sweep gave a ferrying unit a strike and the cleaning then dropped the ferry, so the unit never arrived. Now the draft's ferry is flown.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The air unit stands on the destination airport after the beat, and the enemy next to it lost nothing to a strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiSidesFerryArrivesAtTheOtherAirportAndTheUnitDoesNotStrike()
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell airport = AgentWars.Core.Tests.Battles.Fire.FireFixtures.Ring(world, origin, 1)[0];
        HexCell enemy = AgentWars.Core.Tests.Battles.Fire.FireFixtures.Ring(world, origin, 1)[1];
        SubUnitId plane = BattleWorld.Id(UnitType.Air, 1);
        BattleContext start = AgentWars.Core.Tests.Battles.Fire.FireFixtures.Over(world.With(
            BattleWorld.Sub(world.Ai, UnitType.Air, 1, origin),
            BattleWorld.Sub(world.Human, UnitType.Infantry, 11, enemy)), AgentWars.Core.Tests.Battles.Fire.FireFixtures.Terrain([]));
        start = start with { Battle = start.Battle with { Airports = [origin, airport] } };
        BeatOrders draft = BeatOrders.None with { Ferries = [new BeatFerry(plane, airport)] };

        BeatResult result = Play(start, null, draft);

        Assert.Equal(airport, result.Battle.SubUnits.First(unit => unit.Id == plane).Cell);
        Assert.Empty(result.Fire.AirDice);
    }
}
