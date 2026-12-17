using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of the loss notes that a battle writes for the commanders.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>battleParentLossNotes.test.ts</c>. The case about the history event has no counterpart because the port keeps no match history yet, and the case of a battle with no opposing party has none because a battle here always has one.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleLossNotesTests
{
    /// <summary>Builds a battle between the two owners.</summary>
    /// <remarks>
    /// <para>Purpose: The loss notes read the id, the turn and the two parties of a battle.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A battle on turn 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lead">The lead party.</param>
    /// <param name="opposing">The opposing party.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="id">A number that tells battles apart.</param>
    private static Battle BattleOf(Owner lead, Owner opposing, BattleShape shape, int id) =>
        new(new BattleId("tb-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture)), default(HexCell), 4, new BattleParties(lead, opposing, shape), []);

    /// <summary>Builds a destroyed parent for a case.</summary>
    /// <remarks>
    /// <para>Purpose: Every case needs a parent with an id, an owner and a type.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: An armor parent on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, for a real unit to copy.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="number">Which unit of the owner.</param>
    private static DestroyedBattleParent Parent(MatchState state, Owner owner, int number)
    {
        MatchUnit unit = state.Units.Where(candidate => candidate.Owner == owner).ElementAt(number);
        return new DestroyedBattleParent(unit, "Unit " + unit.Id);
    }

    /// <summary>An AI battle credits each party with the other's parents.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first responsibility case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The other party, or none for a third owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiBattleCreditsEachPartyWithTheOthersParents()
    {
        BattleWorld world = AiOnlyBeatTests.TwoAiWorld();
        Owner third = Owner.Of(new SeatId(3));
        Battle battle = BattleOf(world.Human, world.Ai, BattleShape.TwoParty, 1);
        Assert.Equal([world.Ai], BattleLossNotes.ResponsibleOwners(battle, world.Human));
        Assert.Equal([world.Human], BattleLossNotes.ResponsibleOwners(battle, world.Ai));
        Assert.Null(BattleLossNotes.ResponsibleOwners(battle, third));
    }

    /// <summary>A human battle credits the opposing party for the human and the human for the opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second responsibility case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Each side names the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanBattleCreditsTheOpposingPartyForTheHumanAndTheHumanForTheOpposingParty()
    {
        BattleWorld world = BattleWorld.Start();
        Battle battle = BattleOf(world.Human, world.Ai, BattleShape.WithHuman, 2);
        Assert.Equal([world.Ai], BattleLossNotes.ResponsibleOwners(battle, world.Human));
        Assert.Equal([world.Human], BattleLossNotes.ResponsibleOwners(battle, world.Ai));
    }

    /// <summary>A destroyed parent becomes a loss row with its attribution.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's loss row case: name, type, id, owner, hex, the responsible party and no killers.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestroyedParentBecomesALossRowWithItsAttribution()
    {
        BattleWorld world = AiOnlyBeatTests.TwoAiWorld();
        DestroyedBattleParent parent = Parent(world.State, world.Human, 0);
        LostUnit lost = BattleLossNotes.LostUnitOf(parent, BattleOf(world.Human, world.Ai, BattleShape.TwoParty, 3));
        Assert.Equal([world.Ai], lost.Attribution?.Responsible);
        Assert.Equal(parent.Id, lost.Unit);
        Assert.Equal(parent.Unit.Type, lost.Type);
        Assert.Empty(lost.Attribution?.Killers ?? [new LossKiller(parent.Id, parent.Unit.Type)]);
    }

    /// <summary>Each active AI seat gets the parents in its battle note, split by owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's per-seat write case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The AI seat holds its own parent in its own column and the human's in the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachActiveAiSeatGetsTheParentsInItsBattleNoteSplitByOwner()
    {
        BattleWorld world = BattleWorld.Start();
        Battle battle = BattleOf(world.Human, world.Ai, BattleShape.WithHuman, 4);
        DestroyedBattleParent ai = Parent(world.State, world.Ai, 0);
        DestroyedBattleParent human = Parent(world.State, world.Human, 0);
        MatchState written = BattleLossNotes.Write(world.State, battle, [ai, human]);
        BattleLossEntry entry = Assert.Single(written.Seats.First(seat => seat.Kind == SeatKind.Ai).Memory.BattleLosses);
        Assert.Equal([ai.Id], LossSummaryJson.Read(entry.OwnLossJson).Other.Select(unit => unit.Unit ?? default));
        Assert.Equal([human.Id], LossSummaryJson.Read(entry.OtherLossJson).Other.Select(unit => unit.Unit ?? default));
        Assert.Empty(written.Seats.First(seat => seat.Kind == SeatKind.Human).Memory.BattleLosses);
    }

    /// <summary>A second write adds only the new parent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's merge case: an id is never repeated.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The other column lists the two parents once each, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASecondWriteAddsOnlyTheNewParentAndNeverRepeatsAnId()
    {
        BattleWorld world = BattleWorld.Start();
        Battle battle = BattleOf(world.Human, world.Ai, BattleShape.WithHuman, 5);
        DestroyedBattleParent first = Parent(world.State, world.Human, 0);
        DestroyedBattleParent second = Parent(world.State, world.Human, 1);
        MatchState written = BattleLossNotes.Write(world.State, battle, [first]);
        written = BattleLossNotes.Write(written, battle, [first, second, second]);
        BattleLossEntry entry = Assert.Single(written.Seats.First(seat => seat.Kind == SeatKind.Ai).Memory.BattleLosses);
        Assert.Equal([first.Id, second.Id], LossSummaryJson.Read(entry.OtherLossJson).Other.Select(unit => unit.Unit ?? default));
    }

    /// <summary>A battle write leaves the turn's own row alone, and an empty list writes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's own-row case: the turn notes of the seat do not change, and a second battle has its own entry.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The turn notes are the same and an empty write adds no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleWriteLeavesTheTurnRowAloneAndAnEmptyListWritesNothing()
    {
        BattleWorld world = BattleWorld.Start();
        MatchSeat ai = world.State.Seats.First(seat => seat.Kind == SeatKind.Ai);
        ImmutableArray<TurnNote> notes = [new TurnNote(4, null) { OwnLossJson = "{}", EnemyLossJson = "{}" }];
        MatchState state = world.State.WithSeat(ai.Id, seat => seat with { Memory = seat.Memory with { TurnNotes = notes } });
        MatchState written = BattleLossNotes.Write(state, BattleOf(world.Human, world.Ai, BattleShape.WithHuman, 6), [Parent(state, world.Human, 0)]);
        Assert.Equal(notes, written.Seats.First(seat => seat.Id == ai.Id).Memory.TurnNotes);
        MatchState empty = BattleLossNotes.Write(written, BattleOf(world.Human, world.Ai, BattleShape.WithHuman, 7), []);
        Assert.Single(empty.Seats.First(seat => seat.Id == ai.Id).Memory.BattleLosses);
    }
}
