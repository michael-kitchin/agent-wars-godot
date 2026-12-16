using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Tests the sentences of the control tips.</summary>
/// <remarks>
/// <para>Purpose: Each rule of Electron's tips is proved.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ControlTipsTests
{
    /// <summary>Every control tip kind gives a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryKindHasATip()
    {
        foreach (ControlTipKind kind in Enum.GetValues<ControlTipKind>())
        {
            Assert.False(string.IsNullOrWhiteSpace(ControlTips.Text(kind)), kind.ToString());
        }
    }

    /// <summary>Electron's sentences read letter for letter.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SentencesMatchElectron()
    {
        Assert.Equal("Clear the selection. Queued orders stay.", ControlTips.Text(ControlTipKind.SelectionClose));
        Assert.Equal("Show the orders queued for this turn or beat. Click the selected tab to hide the console and widen the map.", ControlTips.Text(ControlTipKind.OrdersTab));
        Assert.Equal("Show every build queue you own, with production, credits and fielded units against their caps. Click the selected tab to hide the console and widen the map.", ControlTips.Text(ControlTipKind.BuildTab));
        Assert.Equal("Show your order of battle, grouped by unit type, with each unit's hex and status. Click the selected tab to hide the console and widen the map.", ControlTips.Text(ControlTipKind.ForcesTab));
        Assert.Equal("Start the match with the choices on this screen. If the start fails, the screen stays open.", ControlTips.Text(ControlTipKind.StartGame));
        Assert.Equal("Help is not available in this version.", ControlTips.Unavailable("Help"));
    }

    /// <summary>The aim button gives Stop while it is on.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AimButtonChangesWithItsState()
    {
        Assert.Equal("Aim a ranged attack. Turn this on, then double-click the target on the map.", ControlTips.Aim(AimTipKind.Ranged, false));
        Assert.Equal("Stop aiming an air strike. Strikes already in the list stay there.", ControlTips.Aim(AimTipKind.Strike, true));
        Assert.Equal("Aim a missile launch. Turn this on, then double-click any explored hex in range. Each missile launches once.", ControlTips.Aim(AimTipKind.Launch, false));
        Assert.Equal("Stop aiming an air drop. Drops already in the list stay there.", ControlTips.Aim(AimTipKind.AirDrop, true));
    }

    /// <summary>A blocked add button shows its reason, and plain text makes a tip.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AddOpponentAndPlainTips()
    {
        Assert.Equal("Up to 4 sides", ControlTips.AddOpponent("Up to 4 sides"));
        Assert.Equal("Add a side on the next free home.", ControlTips.AddOpponent(null));
        Assert.True(TipText.Plain("  ").IsEmpty);
        Assert.Equal("Hello", TipText.Plain(" Hello ").PlainText());
    }
}
