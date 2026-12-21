using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the labels and choices of the options for several humans.</summary>
/// <remarks>
/// <para>Purpose: Checks the labels and choices of the options for several humans.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanOptionTextsTests
{
    /// <summary>The timer choices are the ones the host accepts.</summary>
    /// <remarks>
    /// <para>Purpose: The timer choices are the ones the host accepts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTurnTimerOffersOffAndFiveLengths()
    {
        Assert.Equal(new int?[] { null, 2, 3, 5, 10, 15 }, HumanOptionTexts.TurnTimers);
        Assert.Equal("Off", HumanOptionTexts.TurnTimerValue(null));
        Assert.Equal("3:00, then staged orders commit", HumanOptionTexts.TurnTimerValue(3));
        Assert.Equal("15:00", HumanOptionTexts.TurnTimerShort(15));
    }

    /// <summary>The human beat limit has the offered values and Unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: The human beat limit has the offered values and Unlimited.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBeatLimitChoicesEndWithUnlimited()
    {
        Assert.Equal(new int?[] { 20, 30, 40, 50, 100, null }, HumanOptionTexts.HumanBeatLimits);
        Assert.Equal("50 beats", HumanOptionTexts.HumanBeatLimitValue(50));
        Assert.Equal("Unlimited", HumanOptionTexts.HumanBeatLimitValue(null));
    }

    /// <summary>The starting value of the battles row follows the seats.</summary>
    /// <remarks>
    /// <para>Purpose: The starting value of the battles row follows the seats.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattlesStartAtEveryBattleWhenAllSeatsAreHumanAndAtHumanAgainstAiOtherwise()
    {
        Assert.Equal(HumanBattles.Every, AgentWars.Core.Battles.HumanBattleDefault.For(true));
        Assert.Equal(HumanBattles.HumanAgainstAi, AgentWars.Core.Battles.HumanBattleDefault.For(false));
    }

    /// <summary>Each value of each option has its own label.</summary>
    /// <remarks>
    /// <para>Purpose: Each value of each option has its own label.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryChoiceHasItsOwnWords()
    {
        Assert.Equal(["Off", "Human against AI", "Every battle with a human"], HumanOptionTexts.BattleChoices.Select(HumanOptionTexts.BattlesValue));
        Assert.Equal(["Standing orders", "Pause and ask the host"], HumanOptionTexts.DropChoices.Select(HumanOptionTexts.DropsValue));
        Assert.Equal(["Any match", "All-human matches only"], HumanOptionTexts.PauseChoices.Select(HumanOptionTexts.PauseValue));
        Assert.Equal(["Own view", "Every side"], HumanOptionTexts.KnockedOutChoices.Select(HumanOptionTexts.KnockedOutValue));
    }

    /// <summary>No value of an enum is missing from its list.</summary>
    /// <remarks>
    /// <para>Purpose: No value of an enum is missing from its list.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryChoiceListCoversTheWholeEnum()
    {
        Assert.Equal(Enum.GetValues<HumanBattles>().Order(), HumanOptionTexts.BattleChoices.Order());
        Assert.Equal(Enum.GetValues<PlayerDrops>().Order(), HumanOptionTexts.DropChoices.Order());
        Assert.Equal(Enum.GetValues<PauseOnDisconnect>().Order(), HumanOptionTexts.PauseChoices.Order());
        Assert.Equal(Enum.GetValues<KnockedOutSee>().Order(), HumanOptionTexts.KnockedOutChoices.Order());
    }

    /// <summary>The tips are not empty and say what each choice does.</summary>
    /// <remarks>
    /// <para>Purpose: The tips are not empty and say what each choice does.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTipsNameTheirChoices()
    {
        Assert.Contains("quarter", HumanOptionTexts.TurnTimerTip, StringComparison.Ordinal);
        Assert.Contains("Unlimited", HumanOptionTexts.HumanBeatLimitTip, StringComparison.Ordinal);
        Assert.Contains("standing orders", HumanOptionTexts.PlayerDropsTip, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("All-human", HumanOptionTexts.PauseTip, StringComparison.Ordinal);
        Assert.Contains("Own view", HumanOptionTexts.KnockedOutSeeTip, StringComparison.Ordinal);
        Assert.Contains("Human against AI", HumanOptionTexts.BattlesTip, StringComparison.Ordinal);
    }
}
