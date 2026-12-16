using AgentWars.Core.Battles;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the beat limit of an AI-only battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's beat limit test that belong to the rules. The three about how the screen ends a battle (<c>aiOnlyBattleEndPresentation</c>, <c>aiOnlyLeaveStartsNextTurn</c> and <c>aiOnlyTimedNoticeStillCloses</c>) belong to the client, which shows no battle before milestone G5, so they are not ported here.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiOnlyBeatLimitTests
{
    /// <summary>A request keeps null and a listed number, and gives 30 otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's five answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestKeepsNullAndAListedNumber()
    {
        Assert.Null(AiOnlyBeatLimit.ForRequest(true, null));
        Assert.Equal(40, AiOnlyBeatLimit.ForRequest(true, 40));
        Assert.Equal(100, AiOnlyBeatLimit.ForRequest(true, 100));
        Assert.Equal(30, AiOnlyBeatLimit.ForRequest(false, null));
        Assert.Equal(30, AiOnlyBeatLimit.ForRequest(true, 7));
    }

    /// <summary>A stored value reads a listed number and anything else is unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 20 for 20, and null for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStoredValueReadsAListedNumber()
    {
        Assert.Equal(20, AiOnlyBeatLimit.FromStored("20"));
        Assert.Null(AiOnlyBeatLimit.FromStored("unlimited"));
        Assert.Null(AiOnlyBeatLimit.FromStored(null));
        Assert.Null(AiOnlyBeatLimit.FromStored("7"));
    }

    /// <summary>The stored text is unlimited or the digits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: <c>unlimited</c> and <c>50</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStoredTextIsUnlimitedOrTheDigits()
    {
        Assert.Equal("unlimited", AiOnlyBeatLimit.ToStored(null));
        Assert.Equal("50", AiOnlyBeatLimit.ToStored(50));
    }

    /// <summary>The limit is reached only by a numbered limit that the beats have met.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False at 19 of 20, true at 20 of 20 and false with no limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLimitIsReachedOnlyWhenMet()
    {
        Assert.False(AiOnlyBeatLimit.Reached(19, 20));
        Assert.True(AiOnlyBeatLimit.Reached(20, 20));
        Assert.False(AiOnlyBeatLimit.Reached(9999, null));
    }

    /// <summary>The sentences say how the battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's limit, exit and quiet sentence cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's three sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSentencesSayHowTheBattleEnded()
    {
        Assert.Equal("The battle reached its maximum of 30 beats.", AiOnlyBeatLimit.LimitSentence(30));
        Assert.Equal("Disengaged: both commanders left the battle.", AiOnlyBeatLimit.ExitSentence());
        Assert.Equal("Disengaged: 3 beats passed with no fighting.", AiOnlyBeatLimit.QuietSentence(3));
    }

    /// <summary>The count of beats left falls to 0 on the last beat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's beats left case. The reference's cases with a fractional beat or limit have no counterpart, because the port's numbers are whole.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 29, 0, 0 and null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBeatsLeftCountDownToZero()
    {
        Assert.Equal(29, AiOnlyBeatLimit.BeatsLeft(1, 30));
        Assert.Equal(0, AiOnlyBeatLimit.BeatsLeft(30, 30));
        Assert.Equal(0, AiOnlyBeatLimit.BeatsLeft(31, 30));
        Assert.Null(AiOnlyBeatLimit.BeatsLeft(25, null));
    }

    /// <summary>The count is urgent at 5 and below, and its label keeps one wording.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's urgent and label cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's five answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCountIsUrgentAtFiveAndBelow()
    {
        Assert.False(AiOnlyBeatLimit.IsUrgent(6));
        Assert.True(AiOnlyBeatLimit.IsUrgent(5));
        Assert.True(AiOnlyBeatLimit.IsUrgent(0));
        Assert.Equal(" (5 left)", AiOnlyBeatLimit.LeftLabel(5));
        Assert.Equal(" (0 left)", AiOnlyBeatLimit.LeftLabel(0));
    }

    /// <summary>The prompt says that the last beat still resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's prompt case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sentence holds the three phrases that the reference checks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePromptSaysTheLastBeatStillResolves()
    {
        string text = AiOnlyBeatLimit.LeftPrompt(0);

        Assert.Contains("Beats left before this battle ends on its own: 0.", text, StringComparison.Ordinal);
        Assert.Contains("This count is 0 on the last beat.", text, StringComparison.Ordinal);
        Assert.Contains("This beat still resolves", text, StringComparison.Ordinal);
    }
}
