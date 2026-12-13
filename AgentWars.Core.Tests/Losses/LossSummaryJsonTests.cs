using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Losses;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Losses;

/// <summary>Checks the JSON of the loss notes.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's loss summary JSON rules.</para>
/// <para>When to use: In the unit test project.</para>
/// <para>Expected outcome: The tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LossSummaryJsonTests
{
    /// <summary>Checks the JSON of a loss note.</summary>
    /// <remarks>
    /// <para>Purpose: The notes are compared with the reference as text, so the field order and spacing must match.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: The groups come in order and the fields of a unit and its attribution in the reference's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WritesTheReferenceLayout()
    {
        Owner one = Owner.Of(LossFixture.One);
        Owner two = Owner.Of(LossFixture.Two);
        var unit = new LostUnit(UnitType.Infantry, "I Infantry", LossFixture.Id("a1-i1"), new LossAttribution(one, LossFixture.Cell("831f92fffffffff"), [two], [new LossKiller(LossFixture.Id("a2-t1"), UnitType.Armor)]));
        string json = LossSummaryJson.Write(PlayerLossSummary.Empty.With(LossBucket.Ranged, [unit]));
        Assert.Equal("{\"ranged\":[{\"unitType\":\"infantry\",\"displayName\":\"I Infantry\",\"unitId\":\"a1-i1\",\"attribution\":{\"ownerId\":\"seat1\",\"lossH3Index\":\"831f92fffffffff\",\"responsibleOwnerIds\":[\"seat2\"],\"killerUnits\":[{\"unitId\":\"a2-t1\",\"unitType\":\"armor\"}]}}],\"melee\":[],\"returnFire\":[],\"airStrike\":[],\"missileStrike\":[],\"other\":[]}", json);
    }

    /// <summary>Checks that a note reads back.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing reads the stored notes.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: Writing the read summary gives the same text, also for unknown owners and a unit with no attribution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadsWhatItWrites()
    {
        Owner one = Owner.Of(LossFixture.One);
        var withUnknown = new LostUnit(UnitType.Armor, "II Armored", LossFixture.Id("a1-t2"), new LossAttribution(one, null, null, []));
        var plain = new LostUnit(UnitType.Naval, "I Fleet", null);
        string json = LossSummaryJson.Write(PlayerLossSummary.Empty.With(LossBucket.Melee, [withUnknown]).With(LossBucket.Other, [plain]));
        Assert.Equal(json, LossSummaryJson.Write(LossSummaryJson.Read(json)));
        Assert.Contains("\"responsibleOwnerIds\":null", json, StringComparison.Ordinal);
    }

    /// <summary>Checks that bad notes do not throw.</summary>
    /// <remarks>
    /// <para>Purpose: The reference never fails on a bad note.</para>
    /// <para>When to use: In the unit tests.</para>
    /// <para>Expected outcome: An empty summary for null, empty, broken and non-object text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadsBadTextAsNothingLost()
    {
        Assert.Equal(LossSummaryJson.Write(PlayerLossSummary.Empty), LossSummaryJson.Write(LossSummaryJson.Read(null)));
        Assert.Equal(LossSummaryJson.Write(PlayerLossSummary.Empty), LossSummaryJson.Write(LossSummaryJson.Read("not json")));
        Assert.Equal(LossSummaryJson.Write(PlayerLossSummary.Empty), LossSummaryJson.Write(LossSummaryJson.Read("[1]")));
        Assert.Empty(LossSummaryJson.Read("{\"ranged\":[{\"displayName\":\"x\"},5]}").Ranged);
    }
}
