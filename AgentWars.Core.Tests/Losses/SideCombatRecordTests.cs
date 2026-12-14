using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Losses;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Checks the combat record of each side.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's side combat record rules.</para>
/// <para>When to use: In the unit test project.</para>
/// <para>Expected outcome: The tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideCombatRecordTests
{
    /// <summary>Makes a lost unit that the given owners are blamed for.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    /// <param name="owner">The owner of the lost unit.</param>
    /// <param name="blamed">The owner to blame.</param>
    private static LostUnit Lost(string id, Owner owner, Owner blamed) => new(UnitType.Infantry, "x", LossFixture.Id(id), new LossAttribution(owner, null, [blamed], []));

    /// <summary>Checks the combat record of a side.</summary>
    /// <remarks>
    /// <para>Purpose: The record counts each loss that is credited to the side, by category, and remembers the latest turns.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: Counts for both directions, with the latest turns of each kind of hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CountsWhoDestroyedWhatAndWhen()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        CombatRecordTurn early = new(3, PlayerLossSummary.Empty.With(LossBucket.Ranged, [Lost("a1-i1", one, two)]), PlayerLossSummary.Empty.With(LossBucket.ReturnFire, [Lost("a2-i1", two, one)]), []);
        CombatRecordTurn late = new(5, PlayerLossSummary.Empty.With(LossBucket.Melee, [Lost("a1-i2", one, two)]), PlayerLossSummary.Empty, [Lost("a2-i2", two, one)]);
        SideCombatRecord record = SideCombatRecords.Build(one, [two], [early, late])?.Records.Single() ?? throw new InvalidOperationException();
        Assert.Equal(new CombatLossCounts(2, 1, 0, 1, 0), record.DestroyedOfYours);
        Assert.Equal(new CombatLossCounts(2, 0, 1, 1, 0), record.DestroyedOfTheirs);
        Assert.Equal(5, record.LatestTurnDestroyedYours);
        Assert.Equal(5, record.LatestTurnAttackedYou);
        Assert.Equal(3, record.LatestTurnStruckYou);
    }

    /// <summary>Checks the empty case.</summary>
    /// <remarks>
    /// <para>Purpose: The reference returns nothing when there are no notes.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: A null set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HasNoRecordWithoutTurns()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        Assert.Null(SideCombatRecords.Build(one, [two], []));
    }

    /// <summary>Checks the span of a record.</summary>
    /// <remarks>
    /// <para>Purpose: A briefing names the first and last turn counted.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The lowest and highest turn numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SpansTheTurnsItWasGiven()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        SideCombatRecordSet? set = SideCombatRecords.Build(one, [two], [new CombatRecordTurn(7, PlayerLossSummary.Empty, PlayerLossSummary.Empty, []), new CombatRecordTurn(4, PlayerLossSummary.Empty, PlayerLossSummary.Empty, [])]);
        Assert.Equal(4, set?.FirstTurn);
        Assert.Equal(7, set?.LastTurn);
    }
}
