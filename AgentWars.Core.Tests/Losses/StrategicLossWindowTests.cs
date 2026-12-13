using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Losses;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Checks the window of battle losses and the recent notes.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's strategic loss window.</para>
/// <para>When to use: In the unit test project.</para>
/// <para>Expected outcome: The tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrategicLossWindowTests
{
    /// <summary>Checks the window of battle losses.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that a turn's notes list, or an earlier battle row listed, is not counted twice.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: Only the second unit is kept, once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepsOnlyBattleLossesTheNotesDoNotList()
    {
        string listed = LossSummaryJson.Write(PlayerLossSummary.Empty.With(LossBucket.Ranged, [new LostUnit(UnitType.Infantry, "I Infantry", LossFixture.Id("a1-i1"))]));
        string battle = LossSummaryJson.Write(PlayerLossSummary.Empty.With(LossBucket.Melee, [new LostUnit(UnitType.Infantry, "I Infantry", LossFixture.Id("a1-i1")), new LostUnit(UnitType.Infantry, "II Infantry", LossFixture.Id("a1-i2"))]));
        TurnNote note = new(3, null) { OwnLossJson = listed };
        Dictionary<int, ImmutableArray<LostUnit>> result = StrategicLossWindow.ReadByTurn([note], [new BattleLossRow(3, battle, null), new BattleLossRow(3, battle, null), new BattleLossRow(9, battle, null)]);
        Assert.Equal([LossFixture.Id("a1-i2")], result[3].Select(unit => unit.Unit ?? default));
        Assert.Single(result);
    }

    /// <summary>Checks the recent notes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads the ten newest notes before the turn.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: Turns 2 to 11 in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadsTheNewestTenNotesOldestFirst()
    {
        ImmutableArray<TurnNote> notes = [.. Enumerable.Range(1, 14).Select(turn => new TurnNote(turn, null))];
        Assert.Equal(Enumerable.Range(2, 10), TurnNoteHistory.Recent(notes, 12).Select(note => note.TurnNumber));
        Assert.Empty(TurnNoteHistory.Recent(default, 12));
    }
}
