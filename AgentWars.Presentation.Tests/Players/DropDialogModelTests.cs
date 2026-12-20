using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the question about a dropped player.</summary>
/// <remarks>
/// <para>Purpose: Checks the question about a dropped player.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DropDialogModelTests
{
    /// <summary>Control gets wait, standing orders and stand-in, and the others' sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Control gets wait, standing orders and stand-in, and the others' sentence.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheThreeChoicesAreWordedForThePlayerInControl()
    {
        DropDialogView view = DropDialogModel.Of(new("Halyard", 15, true, "Gemini 3.5 Flash Lite · Balanced", false, DropAsker.Control));
        Assert.Equal("Halyard dropped out", view.Title);
        Assert.Contains("turn 15", view.Body, StringComparison.Ordinal);
        Assert.Equal([DropAnswerKind.Wait, DropAnswerKind.StandingOrders, DropAnswerKind.StandIn], view.Options.Select(option => option.Kind));
        Assert.Equal("Wait for Halyard", view.Options[0].Title);
        Assert.Equal("Run standing orders", view.Options[1].Title);
        Assert.Equal("Gemini 3.5 Flash Lite · Balanced. Halyard takes it back on rejoin.", view.Options[2].Description);
        Assert.All(view.Options, option => Assert.True(option.Enabled));
        Assert.Equal("Halyard dropped out. The host is deciding.", view.OthersSee);
        Assert.Null(view.Reason);
    }

    /// <summary>No stand-in set up disables the choice and says why.</summary>
    /// <remarks>
    /// <para>Purpose: No stand-in set up disables the choice and says why.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutAStandInTheThirdChoiceIsDisabledWithItsTip()
    {
        DropOption standIn = DropDialogModel.Of(new("Halyard", 2, false, null, false, DropAsker.Control)).Options[2];
        Assert.False(standIn.Enabled);
        Assert.Equal("No stand-in commander is set up", standIn.DisabledTip);
        Assert.StartsWith("Set up a stand-in commander in the lobby", standIn.Description, StringComparison.Ordinal);
    }

    /// <summary>After 2 minutes another player gets the dialog with the reason.</summary>
    /// <remarks>
    /// <para>Purpose: After 2 minutes another player gets the dialog with the reason.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherPlayerAfterTheWaitIsToldWhyTheyAreAsked()
    {
        DropDialogView view = DropDialogModel.Of(new("Halyard", 2, true, null, false, DropAsker.OtherAfterWait));
        Assert.Contains("2 minutes", view.Reason, StringComparison.Ordinal);
        Assert.Null(view.OthersSee);
    }

    /// <summary>The standing orders choice says that the battle is left.</summary>
    /// <remarks>
    /// <para>Purpose: The standing orders choice says that the battle is left.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InABattleStandingOrdersLeaveTheBattle()
    {
        string plain = DropDialogModel.Of(new("H", 2, false, null, false, DropAsker.Control)).Options[1].Description;
        string battle = DropDialogModel.Of(new("H", 2, false, null, true, DropAsker.Control)).Options[1].Description;
        Assert.DoesNotContain("battle", plain, StringComparison.Ordinal);
        Assert.Contains("leaves the battle", battle, StringComparison.Ordinal);
    }
}
