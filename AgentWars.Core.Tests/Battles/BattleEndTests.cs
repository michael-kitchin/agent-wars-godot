using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of closing a battle and of the units it destroys.</summary>
/// <remarks>
/// <para>Purpose: Ports the end cases of the reference's <c>tacticalBattleSession.test.ts</c>: the three ways to end a session, the half threshold, the list of destroyed parents and the loss notes that follow.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleEndTests
{
    /// <summary>Picks a parent of an owner whose full roster of sub-units is at least the given size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>pickParentForTest</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The first such parent in the roster.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is none.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="minimum">The smallest number of sub-units.</param>
    /// <param name="skip">A parent not to pick.</param>
    private static MatchUnit Pick(MatchState state, Owner owner, int minimum, UnitId? skip = null) =>
        state.Units.First(unit => unit.Owner == owner && unit.Id != skip && BattleRanges.SubUnitCount(unit.Type) >= minimum);

    /// <summary>Builds the sub-units of a parent.</summary>
    /// <remarks>
    /// <para>Purpose: A parent in the battle is its slots from 1 to the count kept.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The sub-units on the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The parent.</param>
    /// <param name="count">How many sub-units are left.</param>
    /// <param name="cell">The cell they stand on.</param>
    private static IEnumerable<SubUnit> Subs(MatchUnit parent, int count, HexCell cell) =>
        Enumerable.Range(1, count).Select(slot => new SubUnit(new SubUnitId(parent.Id, slot), parent.Owner, parent.Type, cell));

    /// <summary>Starts a battle with the given parents in the state.</summary>
    /// <remarks>
    /// <para>Purpose: The state of a battle in which each given parent keeps some of its sub-units and the baseline is the count placed at the start.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A state with the battle set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="parties">The parties.</param>
    /// <param name="parents">Each parent with the number of its sub-units that are left.</param>
    /// <param name="withBaseline">Whether the battle holds the counts placed at the start.</param>
    private static MatchState Battling(BattleWorld world, BattleParties parties, IReadOnlyList<(MatchUnit Parent, int Left)> parents, bool withBaseline = true)
    {
        SubUnit[] units = [.. parents.SelectMany(row => Subs(row.Parent, row.Left, world.Center))];
        BattleContext made = world.On(AgentWars.Core.Terrain.TerrainKind.Plains, 4, units);
        Battle battle = made.Battle with
        {
            Parties = parties,
            InitialPlaced = withBaseline ? parents.ToImmutableSortedDictionary(row => row.Parent.Id, row => BattleRanges.SubUnitCount(row.Parent.Type)) : ImmutableSortedDictionary<UnitId, int>.Empty,
        };
        return made.State with { Battle = battle };
    }

    /// <summary>Leaves the state of a human battle where the human parent is below, at or above half.</summary>
    /// <remarks>
    /// <para>Purpose: The common setup of the threshold cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The state, the parent and its baseline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="left">Gives how many sub-units are left from the baseline.</param>
    /// <param name="withBaseline">Whether the battle holds the counts placed at the start.</param>
    private static (MatchState State, MatchUnit Parent, int Baseline) HumanBattle(BattleWorld world, Func<int, int> left, bool withBaseline = true)
    {
        MatchUnit parent = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        int baseline = BattleRanges.SubUnitCount(parent.Type);
        return (Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(parent, left(baseline)), (foe, BattleRanges.SubUnitCount(foe.Type))], withBaseline), parent, baseline);
    }

    /// <summary>With step losses a voluntary exit removes no parent that still has a survivor, and wears it down instead.</summary>
    [Fact]
    public void WithStepLossesAnExitWearsAParentDownAndRemovesNone()
    {
        BattleWorld world = BattleWorld.Start();
        (MatchState state, MatchUnit parent, _) = HumanBattle(world, _ => 1);
        state = state with { Settings = state.Settings with { StepLosses = true } };

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        Assert.Empty(ended.Destroyed);
        Assert.Equal(AgentWars.Core.Strength.UnitStrength.MaxHits(state.Settings, parent.Type) - 1, ended.State.Units.Single(unit => unit.Id == parent.Id).StepsLost);
    }

    /// <summary>With step losses an exit without damage changes no parent, at each strength.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AnExitWithoutDamageChangesNoParent(int entered)
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        MatchState state = Damaged(world, mine, foe, entered, BattleRanges.SubUnitCount(mine.Type), 0);

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        Assert.Equal(entered, ended.State.Units.Single(unit => unit.Id == mine.Id).StepsLost);
    }

    /// <summary>Damage with no sub-unit destroyed can cost the parent a step.</summary>
    [Fact]
    public void DamageWithoutADestroyedSubUnitCostsAStep()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        int count = BattleRanges.SubUnitCount(mine.Type);
        MatchState state = Damaged(world, mine, foe, 0, count, 1);

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        Assert.Equal(1, ended.State.Units.Single(unit => unit.Id == mine.Id).StepsLost);
    }

    /// <summary>A sub-unit that found no room counts as unhurt.</summary>
    [Fact]
    public void ASubUnitWithoutRoomCountsAsUnhurt()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        MatchState state = Damaged(world, mine, foe, 0, 1, 0);
        state = state with { Battle = state.Battle! with { InitialPlaced = state.Battle.InitialPlaced.SetItem(mine.Id, 1) } };

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        Assert.Equal(0, ended.State.Units.Single(unit => unit.Id == mine.Id).StepsLost);
    }

    /// <summary>A file from before, saved in a battle with fewer and whole sub-units, gives no unit more hits than it entered with.</summary>
    [Fact]
    public void AnOlderBattleNeverGivesBackAHit()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        int count = BattleRanges.SubUnitCount(mine.Type);
        MatchState state = Damaged(world, mine, foe, 1, count - 1, -1);
        state = state with { Battle = state.Battle! with { InitialPlaced = state.Battle.InitialPlaced.SetItem(mine.Id, count - 1) } };

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        Assert.Equal(1, ended.State.Units.Single(unit => unit.Id == mine.Id).StepsLost);
    }

    /// <summary>Makes a human battle with step losses, in which a parent entered with some steps lost and keeps some sub-units, each with some steps lost.</summary>
    /// <param name="world">The world.</param>
    /// <param name="mine">The parent.</param>
    /// <param name="foe">The other side's parent.</param>
    /// <param name="entered">The steps the parent had lost when it entered.</param>
    /// <param name="left">The sub-units left of the parent.</param>
    /// <param name="each">The steps each left sub-unit has lost beyond the entered ones, or -1 for whole sub-units.</param>
    private static MatchState Damaged(BattleWorld world, MatchUnit mine, MatchUnit foe, int entered, int left, int each)
    {
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(mine, left), (foe, 1)]);
        return state with
        {
            Settings = state.Settings with { StepLosses = true },
            Units = [.. state.Units.Select(unit => unit.Id == mine.Id ? unit with { StepsLost = entered } : unit)],
            Battle = state.Battle! with { SubUnits = [.. state.Battle.SubUnits.Select(sub => sub.Parent == mine.Id ? sub with { StepsLost = each < 0 ? 0 : entered + each } : sub)] },
        };
    }

    /// <summary>A battle gives each survivor one fight under fire, its lost steps as hits, and one kill for each parent destroyed on the other side, cargo apart.</summary>
    [Fact]
    public void ABattleWritesFightsHitsAndKillsIntoTheRecords()
    {
        BattleWorld world = BattleWorld.Start();
        (MatchState state, MatchUnit parent, _) = HumanBattle(world, _ => 1);
        MatchUnit foe = state.Units.First(unit => state.Battle!.InitialPlaced.ContainsKey(unit.Id) && unit.Owner == world.Ai);
        MatchUnit sunk = state.Units.First(unit => unit.Owner == world.Ai && unit.Id != foe.Id);
        MatchUnit cargo = state.Units.First(unit => unit.Owner == world.Ai && unit.Id != foe.Id && unit.Id != sunk.Id) with { Carrier = sunk.Id };
        int turn = state.Battle!.StrategicTurn;
        state = state with
        {
            Settings = state.Settings with { StepLosses = true },
            Units = [.. state.Units.Where(unit => unit.Id != sunk.Id && unit.Id != cargo.Id)],
            Battle = state.Battle with { DestroyedParents = [new DestroyedBattleParent(sunk, "sunk"), new DestroyedBattleParent(cargo, "cargo")] },
            ServiceRecords = state.ServiceRecords.SetItem(foe.Id, new ServiceRecord { Fights = 1, LastFoughtTurn = turn }),
        };

        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);

        ServiceRecord mine = ServiceLookup.Of(ended.State, parent.Id);
        Assert.Equal((1, 1, 1), (mine.Fights, mine.FightsUnderFire, mine.Kills));
        Assert.True(mine.HitsTaken > 0);
        ServiceRecord theirs = ServiceLookup.Of(ended.State, foe.Id);
        Assert.Equal((1, 1, 0), (theirs.Fights, theirs.FightsUnderFire, theirs.Kills));
    }

    /// <summary>Ending when there is no battle leaves the match as it is.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No battle and nothing destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EndingWithNoBattleKeepsTheSessionInactive()
    {
        BattleWorld world = BattleWorld.Start();
        BattleEnd ended = BattleSession.End(world.Map, world.State, BattleEndMode.Plain);
        Assert.Null(ended.State.Battle);
        Assert.Empty(ended.Destroyed);
    }

    /// <summary>A human exit removes a parent that fell strictly below half.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's below-half case, with its listed row: side, type and name.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The parent is gone and is listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanExitRemovesAParentBelowHalfAndListsIt()
    {
        BattleWorld world = BattleWorld.Start();
        (MatchState state, MatchUnit parent, _) = HumanBattle(world, baseline => Math.Max(1, (baseline - 1) / 2));
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);
        Assert.DoesNotContain(ended.State.Units, unit => unit.Id == parent.Id);
        DestroyedBattleParent row = Assert.Single(ended.Destroyed, listed => listed.Id == parent.Id);
        Assert.Equal(world.Human, row.Owner);
        Assert.Equal(parent.Type, row.Unit.Type);
        Assert.NotEmpty(row.DisplayName);
    }

    /// <summary>A human exit keeps a parent that is exactly at half.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's exact-half case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The parent stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanExitKeepsAParentAtExactlyHalf()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit parent = world.State.Units.First(unit => unit.Owner == world.Human && BattleRanges.SubUnitCount(unit.Type) % 2 == 0);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(parent, BattleRanges.SubUnitCount(parent.Type) / 2), (foe, 1)]);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);
        Assert.Contains(ended.State.Units, unit => unit.Id == parent.Id);
    }

    /// <summary>A human exit removes nothing when one side is already gone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's annihilation case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The weakened parent stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanExitRemovesNothingWhenOneSideIsGone()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit parent = Pick(world.State, world.Human, 3);
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(parent, 1)]);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);
        Assert.Contains(ended.State.Units, unit => unit.Id == parent.Id);
    }

    /// <summary>A battle with no stored baseline uses the count of the type.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's legacy snapshot case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The parent is removed as with a stored baseline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleWithNoBaselineUsesTheTheoreticalCount()
    {
        BattleWorld world = BattleWorld.Start();
        (MatchState state, MatchUnit parent, _) = HumanBattle(world, baseline => Math.Max(1, (baseline - 1) / 2), false);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);
        Assert.DoesNotContain(ended.State.Units, unit => unit.Id == parent.Id);
    }

    /// <summary>A human exit can remove several parents.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's multi-parent case: one of each side.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Both parents are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanExitCanRemoveSeveralParents()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 3);
        MatchUnit theirs = Pick(world.State, world.Ai, 3);
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(mine, Math.Max(1, (BattleRanges.SubUnitCount(mine.Type) - 1) / 2)), (theirs, Math.Max(1, (BattleRanges.SubUnitCount(theirs.Type) - 1) / 2))]);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Human);
        Assert.DoesNotContain(ended.State.Units, unit => unit.Id == mine.Id || unit.Id == theirs.Id);
    }

    /// <summary>A plain end applies no elimination.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's non-voluntary case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The weakened parent stays and the battle is cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlainEndAppliesNoElimination()
    {
        BattleWorld world = BattleWorld.Start();
        (MatchState state, MatchUnit parent, _) = HumanBattle(world, baseline => Math.Max(1, (baseline - 1) / 2));
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.Plain);
        Assert.Contains(ended.State.Units, unit => unit.Id == parent.Id);
        Assert.Null(ended.State.Battle);
    }

    /// <summary>Builds a battle of two AI parties where the lead's parent is weakened.</summary>
    /// <remarks>
    /// <para>Purpose: The common setup of the two-party exit cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The world, the state and the weakened parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="foeStays">Whether the opposing party keeps a sub-unit.</param>
    private static (BattleWorld World, MatchState State, MatchUnit Parent) TwoPartyBattle(bool foeStays)
    {
        BattleWorld world = AiOnlyBeatTests.TwoAiWorld();
        MatchUnit parent = Pick(world.State, world.Human, 3);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        (MatchUnit, int)[] rows = [(parent, Math.Max(1, (BattleRanges.SubUnitCount(parent.Type) - 1) / 2)), .. foeStays ? [(foe, 1)] : Array.Empty<(MatchUnit, int)>()];
        return (world, Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.TwoParty), rows), parent);
    }

    /// <summary>A two-party exit removes a weakened parent while both parties remain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two-party case, and its loss note under the other party.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The parent is gone, the battle is cleared and the lead's note blames the opposing party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATwoPartyExitRemovesAWeakenedParentAndNotesItUnderTheOtherParty()
    {
        (BattleWorld world, MatchState state, MatchUnit parent) = TwoPartyBattle(true);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.TwoParty);
        Assert.DoesNotContain(ended.State.Units, unit => unit.Id == parent.Id);
        Assert.Null(ended.State.Battle);
        LostUnit lost = ResponsibleOf(ended.State, state.Battle?.Id ?? throw new InvalidOperationException("No battle"), parent.Id);
        Assert.Equal([world.Ai], lost.Attribution?.Responsible);
    }

    /// <summary>A two-party exit removes nothing more when a party is already gone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's gone-party case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The weakened parent stays and the battle is cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATwoPartyExitRemovesNothingWhenAPartyIsGone()
    {
        (BattleWorld world, MatchState state, MatchUnit parent) = TwoPartyBattle(false);
        BattleEnd ended = BattleSession.End(world.Map, state, BattleEndMode.TwoParty);
        Assert.Contains(ended.State.Units, unit => unit.Id == parent.Id);
        Assert.Null(ended.State.Battle);
    }

    /// <summary>Reads the loss row that an AI seat holds for a destroyed parent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>battleRowUnits</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The unit of the first active AI seat's note.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when there is no such note.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="parent">The destroyed parent.</param>
    private static LostUnit ResponsibleOf(MatchState state, BattleId battle, UnitId parent)
    {
        MatchSeat seat = state.Seats.First(candidate => candidate.Kind == SeatKind.Ai && candidate.IsActive);
        AgentWars.Core.Memories.BattleLossEntry entry = seat.Memory.BattleLosses.First(note => note.Battle == battle);
        return new[] { entry.OwnLossJson, entry.OtherLossJson }.SelectMany(json => LossSummaryJson.Read(json).Other).First(unit => unit.Unit == parent);
    }

    /// <summary>Eliminating every sub-unit of a parent records it, and a surviving parent is not listed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sync case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The eliminated parent is listed once and the survivor is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EliminatingEverySubUnitRecordsTheParentAndLeavesASurvivorOffTheList()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 1);
        MatchUnit foe = Pick(world.State, world.Ai, 1);
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(mine, 2), (foe, 2)]);
        Battle battle = state.Battle ?? throw new InvalidOperationException("No battle");
        (MatchState after, ImmutableArray<MatchUnit> removed) = ParentLoss.Sync(state, battle.SubUnits, battle.SubUnits.Where(unit => unit.Id.Parent != mine.Id));
        (MatchState written, Battle noted) = BattleDestroyed.Record(after, battle, BattleDestroyed.Describe(removed, state.Units));
        Assert.Contains(noted.DestroyedParents, row => row.Id == mine.Id);
        Assert.DoesNotContain(noted.DestroyedParents, row => row.Id == foe.Id);
        LostUnit lost = ResponsibleOf(written, battle.Id, mine.Id);
        Assert.Equal([world.Ai], lost.Attribution?.Responsible);
    }

    /// <summary>Deleting a parent that is already gone does not record it again.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's missing-parent case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The parent is listed once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DeletingAParentThatIsGoneDoesNotRecordItAgain()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit mine = Pick(world.State, world.Human, 1);
        MatchState state = Battling(world, new BattleParties(world.Human, world.Ai, BattleShape.WithHuman), [(mine, 2)]);
        Battle battle = state.Battle ?? throw new InvalidOperationException("No battle");
        (MatchState first, ImmutableArray<MatchUnit> removed) = ParentLoss.Delete(state, mine.Id);
        (MatchState second, ImmutableArray<MatchUnit> again) = ParentLoss.Delete(first, mine.Id);
        Assert.Empty(again);
        (MatchState noted, Battle recorded) = BattleDestroyed.Record(second, battle, BattleDestroyed.Describe(removed, state.Units));
        (_, Battle twice) = BattleDestroyed.Record(noted, recorded, BattleDestroyed.Describe(removed, state.Units));
        Assert.Single(twice.DestroyedParents, row => row.Id == mine.Id);
    }
}
