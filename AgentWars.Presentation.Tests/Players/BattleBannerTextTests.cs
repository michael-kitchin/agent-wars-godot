using System.Collections.Immutable;
using AgentWars.Core.Text;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the words of the battle banner and the list of names.</summary>
/// <remarks>
/// <para>Purpose: Checks the words of the battle banner and the list of names.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleBannerTextTests
{
    /// <summary>Names join with commas and and.</summary>
    /// <remarks>
    /// <para>Purpose: Names join with commas and and.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneSideTwoSidesAndThreeSidesReadNaturally()
    {
        Assert.Equal("A is fighting a battle in Asia.", BattleBannerText.Of(new(["A"], "Asia", 2, false)).Title);
        Assert.Equal("A and B are fighting a battle in Asia.", BattleBannerText.Of(new(["A", "B"], "Asia", 2, false)).Title);
        Assert.Equal("A, B and C", ProseList.WithAnd(["A", "B", "C"]));
        Assert.Equal(string.Empty, ProseList.WithAnd([]));
    }

    /// <summary>Without a continent the sentence has no place.</summary>
    /// <remarks>
    /// <para>Purpose: Without a continent the sentence has no place.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingContinentIsLeftOut()
    {
        Assert.Equal("A is fighting a battle.", BattleBannerText.Of(new(["A"], null, 2, true)).Title);
        Assert.Equal("A battle is being fought.", BattleBannerText.Of(new([], "  ", 2, true)).Title);
    }

    /// <summary>Watch is shown only when the seat sees the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Watch is shown only when the seat sees the battle.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WatchFollowsWhatTheSeatSees()
    {
        Assert.True(BattleBannerText.Of(new(["A"], null, 1, true)).ShowWatch);
        Assert.False(BattleBannerText.Of(new(["A"], null, 1, false)).ShowWatch);
    }
}
