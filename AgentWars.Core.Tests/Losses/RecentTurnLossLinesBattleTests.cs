using System.Collections.Immutable;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Tests of how the battle losses of a turn are listed in the recent turn notes.</summary>
/// <remarks>
/// <para>Purpose: Ports the three battle cases of the reference's <c>recentTurnLossLines.test.ts</c>. The other cases of that file are covered by the exported notes tests.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecentTurnLossLinesBattleTests
{
    /// <summary>The hex that every case names.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>hA</c>, shown with the code <c>QX</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell HexA = HexCell.Parse("81007ffffffffff");

    /// <summary>A second hex, for the cap case.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>hB</c>, shown with the code <c>RB</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell HexB = HexCell.Parse("81113ffffffffff");

    /// <summary>Builds the naming of the second seat among three.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's input: the notes of an AI seat with a human and another AI seat in the match.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A naming whose own side is seat 2, and the three seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (LossNaming Naming, Owner Human, Owner Own, Owner Third) Naming()
    {
        (_, MatchState state) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        Owner own = Owner.Of(state.Seats[1].Id);
        return (new LossNaming(own, state.Seats, cell => cell == HexA ? "QX" : cell == HexB ? "RB" : null), Owner.Of(state.Seats[0].Id), own, Owner.Of(state.Seats[2].Id));
    }

    /// <summary>Builds a lost unit with its attribution.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>unit</c> helper.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: An armor or infantry unit destroyed at the hex with the given responsible side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit id.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="responsible">The responsible side.</param>
    private static LostUnit Lost(string id, UnitType type, Owner owner, HexCell hex, Owner responsible) =>
        new(type, id, LossFixture.Id(id), new LossAttribution(owner, hex, [responsible], []));

    /// <summary>A battle loss prints under its owner with the Battle cause and no killer counts.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first battle case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The two headers and one line under each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleLossPrintsUnderItsOwnerWithTheBattleCause()
    {
        (LossNaming naming, Owner human, Owner own, Owner third) = Naming();
        CombatRecordTurn turn = new(4, PlayerLossSummary.Empty, PlayerLossSummary.Empty, [Lost("a2-t1", UnitType.Armor, own, HexA, third), Lost("h1-t1", UnitType.Armor, human, HexA, own)]);
        Assert.Equal(["- Your Losses:", $"  - by {naming.ResponsibleName(third)}, Battle at QX: a2-t1", "- Losses of h1:", "  - by you, Battle at QX: h1-t1"], RecentTurnLossLines.Build(naming, turn, null));
    }

    /// <summary>A battle loss and a ranged loss by the same side at one hex are two lines, ranged first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second battle case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The ranged line then the battle line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleLossAndARangedLossBySameSideAtOneHexAreTwoLinesRangedFirst()
    {
        (LossNaming naming, Owner human, Owner own, _) = Naming();
        CombatRecordTurn turn = new(4, PlayerLossSummary.Empty.With(LossBucket.Ranged, [Lost("a2-i3", UnitType.Infantry, own, HexA, human)]), PlayerLossSummary.Empty, [Lost("a2-t1", UnitType.Armor, own, HexA, human)]);
        Assert.Equal(["- Your Losses:", $"  - by {naming.ResponsibleName(human)}, Ranged attack at QX: a2-i3", $"  - by {naming.ResponsibleName(human)}, Battle at QX: a2-t1"], RecentTurnLossLines.Build(naming, turn, null));
    }

    /// <summary>A cap counts a battle group like any other group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third battle case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The battle group is dropped and the closing line counts it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACapCountsABattleGroupLikeAnyOtherGroup()
    {
        (LossNaming naming, Owner human, Owner own, Owner third) = Naming();
        CombatRecordTurn turn = new(4, PlayerLossSummary.Empty.With(LossBucket.Ranged, [Lost("a2-i3", UnitType.Infantry, own, HexA, human)]), PlayerLossSummary.Empty, [Lost("a2-t1", UnitType.Armor, own, HexB, third)]);
        List<string> lines = RecentTurnLossLines.Build(naming, turn, 1);
        Assert.Equal("- 1 more loss group on this turn is not listed.", lines[^1]);
        Assert.DoesNotContain(lines, line => line.Contains("Battle", StringComparison.Ordinal));
    }
}
