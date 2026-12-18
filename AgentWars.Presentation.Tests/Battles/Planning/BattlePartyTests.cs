using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Battles.Planning;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests which clients play a party of a battle.</summary>
/// <remarks>
/// <para>Purpose: A seat can change hands during a battle, so the answer must follow the newest view.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattlePartyTests
{
    /// <summary>The lead and the opposing seat are parties, a third seat and an observer are not.</summary>
    [Fact]
    public void LeadAndOpposingArePartiesAndNobodyElseIs()
    {
        var view = BattleSamples.View(1);

        Assert.True(BattleParty.Of(view, new SeatId(1), false));
        Assert.True(BattleParty.Of(view, new SeatId(2), false));
        Assert.False(BattleParty.Of(view, new SeatId(3), false));
        Assert.False(BattleParty.Of(view, new SeatId(1), true));
        Assert.False(BattleParty.Of(view, null, false));
    }

    /// <summary>A view whose lead changed between two calls gives a new answer.</summary>
    [Fact]
    public void ALeadThatChangesBetweenTwoViewsChangesTheAnswer()
    {
        var before = BattleSamples.View(1);
        var after = before with { Lead = AgentWars.Core.State.Owner.Of(new SeatId(3)) };

        Assert.True(BattleParty.Of(before, new SeatId(1), false));
        Assert.False(BattleParty.Of(after, new SeatId(1), false));
        Assert.True(BattleParty.Of(after, new SeatId(3), false));
    }
}
