using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Tests.Network;

/// <summary>Checks when a view that arrives belongs to another match.</summary>
/// <remarks>
/// <para>Purpose: A guest who comes back after the host started the next match must not see its views drawn on the old match.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AnotherMatchRuleTests
{
    /// <summary>The next turn and a repeat of the same turn belong to the match on screen.</summary>
    [Theory]
    [InlineData(5, 5)]
    [InlineData(5, 6)]
    public void TheSameMatchGoesOn(int newest, int arriving) =>
        Assert.False(AnotherMatchRule.Starts("western_europe", newest, false, "western_europe", arriving, false));

    /// <summary>The end of the match on screen is not another match, also when it repeats.</summary>
    [Fact]
    public void TheEndOfTheMatchOnScreenIsNotAnother() =>
        Assert.False(AnotherMatchRule.Starts("western_europe", 9, true, "western_europe", 9, true));

    /// <summary>Another map, an earlier turn and a plain view after the end each start another match.</summary>
    [Theory]
    [InlineData("global", 5, false, false)]
    [InlineData("western_europe", 3, false, false)]
    [InlineData("western_europe", 5, true, false)]
    public void AnotherMapAnEarlierTurnOrAViewAfterTheEndStartsAnother(string map, int turn, bool ended, bool isFinal) =>
        Assert.True(AnotherMatchRule.Starts("western_europe", 5, ended, map, turn, isFinal));
}
