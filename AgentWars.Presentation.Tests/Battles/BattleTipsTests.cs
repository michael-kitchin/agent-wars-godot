using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the tips of the battle screen's controls.</summary>
/// <remarks>
/// <para>Purpose: Proves that the sentences are the reference's, with the two differences that the documents list.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleTipsTests
{
    /// <summary>The Ok tips read as the reference words them.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOkTipsAreTheReferences()
    {
        Assert.Equal("Close this result and return to the world map. The next turn does not start until you press Ready.", ControlTips.Text(ControlTipKind.BattleResultOk));
        Assert.Equal("Close this result now and return to the world map. The next turn starts then if \"Start the next turn when every commander is ready\" is checked.", ControlTips.Text(ControlTipKind.BattleResultTimedOk));
    }

    /// <summary>Exit Battle and the force bar leave out what an observer cannot use.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the two differences from the reference.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExitAndForceBarAreWordedForAnObserver()
    {
        Assert.DoesNotContain("orders", ControlTips.Text(ControlTipKind.ExitBattle), StringComparison.Ordinal);
        Assert.DoesNotContain("exact", ControlTips.Text(ControlTipKind.BattleForceBar), StringComparison.Ordinal);
    }
}
