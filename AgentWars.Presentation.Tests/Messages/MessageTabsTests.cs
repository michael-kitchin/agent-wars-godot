using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests the tabs of the message window.</summary>
/// <remarks>
/// <para>Purpose: Checks the rules of Electron's `commanderMessageTabs.ts`: tabs in side order that start off, words that enable and choose a tab, silence, and a click.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageTabsTests
{
    /// <summary>Makes a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Short names for the sides in the cases below.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number.</param>
    private static SeatId Seat(int number) => new(number);

    /// <summary>Makes a dispatch.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's words for a case.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A dispatch of turn 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's side.</param>
    /// <param name="strategy">The strategy note.</param>
    private static CommanderDispatch Says(int seat, string? strategy) => new(Seat(seat), 3, null, strategy, []);

    /// <summary>Makes the tabs of three opponents.</summary>
    /// <remarks>
    /// <para>Purpose: Three AI sides in a mixed order, as a match with one human has.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MessageTabs Three() => MessageTabs.Start([(Seat(4), "Four"), (Seat(2), "Two"), (Seat(3), "Three")]);

    /// <summary>Three opponents.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists opponents by number and turns each tab on only for words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The order is 2, 3, 4, no tab is on and none is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTabStartsOffInSideOrder()
    {
        MessageTabs tabs = Three();

        Assert.Equal([2, 3, 4], tabs.Tabs.Select(tab => tab.Seat.Number));
        Assert.All(tabs.Tabs, tab => Assert.False(tab.Enabled));
        Assert.Null(tabs.Selected);
        Assert.False(tabs.AnyEnabled);
    }

    /// <summary>A strategy note arrives.</summary>
    /// <remarks>
    /// <para>Purpose: The newest words choose their tab and replace its body.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tab is on and chosen, and a later note of another side moves the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WordsEnableAndChooseTheTab()
    {
        MessageTabs tabs = Three().Arrive(Says(3, "first"));

        Assert.Equal(Seat(3), tabs.Selected);
        Assert.Equal("first", tabs.Tabs[1].Spoken!.Strategy);
        tabs = tabs.Arrive(Says(2, "second")).Arrive(Says(3, "third"));
        Assert.Equal(Seat(3), tabs.Selected);
        Assert.Equal("third", tabs.Tabs[1].Spoken!.Strategy);
        Assert.True(tabs.Tabs[0].Enabled);
        Assert.False(tabs.Tabs[2].Enabled);
    }

    /// <summary>A dispatch whose texts hold only blank space.</summary>
    /// <remarks>
    /// <para>Purpose: A tab turns on for prose, and blank space is not prose.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlankWordsAreNoWords()
    {
        MessageTabs tabs = Three();

        Assert.Same(tabs, tabs.Arrive(new CommanderDispatch(Seat(2), 3, null, null, [])));
        Assert.Null(CommanderDispatch.Prose("  \n "));
        Assert.Equal("a", CommanderDispatch.Prose(" a "));
    }

    /// <summary>A human side or an unknown side speaks.</summary>
    /// <remarks>
    /// <para>Purpose: Only AI opponents have tabs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tabs stay as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WordsOfASideWithNoTabChangeNothing()
    {
        MessageTabs tabs = Three();

        Assert.Same(tabs, tabs.Arrive(Says(1, "hello")));
    }

    /// <summary>A consult ends with no words.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks the tab so its reason does not show and so the tab stays off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A reason line is cleared, and the choice with it when the tab was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SilenceKeepsATabOffAndClearsItsReason()
    {
        MessageTabs tabs = Three().Absent(Seat(2), "Knocked out on turn 3.");
        Assert.True(tabs.Tabs[0].Enabled);

        MessageTabs silent = tabs.Silent(Seat(2));

        Assert.False(silent.Tabs[0].Enabled);
        Assert.True(silent.Tabs[0].ConsultedWithoutProse);
        Assert.Null(silent.Tabs[0].Absence);
        Assert.Equal(Seat(3), silent.Arrive(Says(3, "x")).Silent(Seat(2)).Selected);
        Assert.Equal("x", silent.Arrive(Says(3, "x")).Silent(Seat(3)).Tabs[1].Spoken!.Strategy);
    }

    /// <summary>A reason arrives for a tab with words.</summary>
    /// <remarks>
    /// <para>Purpose: Words win over a reason.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tab keeps its words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReasonDoesNotTouchATabThatHasWords()
    {
        MessageTabs tabs = Three().Arrive(Says(2, "plan"));

        Assert.Same(tabs, tabs.Absent(Seat(2), "Knocked out on turn 3."));
    }

    /// <summary>A click on a tab that is off.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables the button.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The choice stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATabThatIsOffCannotBeChosen()
    {
        MessageTabs tabs = Three().Arrive(Says(2, "plan"));

        Assert.Same(tabs, tabs.Choose(Seat(4)));
        Assert.Equal(Seat(2), tabs.Choose(Seat(2)).Selected);
    }

    /// <summary>A new round of words.</summary>
    /// <remarks>
    /// <para>Purpose: The marks of the last round must not hold a tab off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every tab is unmarked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ResetForgetsTheMarks()
    {
        MessageTabs tabs = Three().Silent(Seat(4)).Reset();

        Assert.All(tabs.Tabs, tab => Assert.False(tab.ConsultedWithoutProse));
    }
}
