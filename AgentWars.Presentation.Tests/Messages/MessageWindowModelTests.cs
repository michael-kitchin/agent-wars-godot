using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests when the message window opens, what it shows and when it closes.</summary>
/// <remarks>
/// <para>Purpose: Checks Electron's `showCommanderMessageTabs`, the 24 second interval and each reason for silence.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageWindowModelTests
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

    /// <summary>The three opponents of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Sides 2, 3 and 4 are AI sides. Side 1 is a human and has no tab.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The sides and names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (SeatId Seat, string Label)[] Sides = [(new SeatId(2), "Two"), (new SeatId(3), "Three"), (new SeatId(4), "Four")];

    /// <summary>Nothing is known about any commander.</summary>
    /// <remarks>
    /// <para>Purpose: The table that most cases pass.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: An empty table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<SeatId, SeatStanding> NoStandings = [];

    /// <summary>Makes a dispatch with a strategy note.</summary>
    /// <remarks>
    /// <para>Purpose: Words for a case.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A dispatch of turn 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's side.</param>
    /// <param name="strategy">The note, or null for silence.</param>
    private static CommanderDispatch Says(int seat, string? strategy) => new(Seat(seat), 3, null, strategy, []);

    /// <summary>A dispatch with no prose to a shut window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens only for words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The window stays shut.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SilenceAloneDoesNotOpenTheWindow()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(2, null)], NoStandings);

        Assert.False(window.Open);
        Assert.Same(MessageWindowModel.Shut, window);
    }

    /// <summary>A note from side 3.</summary>
    /// <remarks>
    /// <para>Purpose: The window shows the tabs, chooses the one that spoke and counts 24 seconds.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: It is open, side 3 is chosen and 24 seconds are left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WordsOpenTheWindowFor24SecondsAndChooseTheTab()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], NoStandings);

        Assert.True(window.Open);
        Assert.Equal(Seat(3), window.Tabs.Selected);
        Assert.Equal(24d, window.Left);
        Assert.Equal([false, true, false], window.Tabs.Tabs.Select(tab => tab.Enabled));
    }

    /// <summary>A second note, 20 seconds later.</summary>
    /// <remarks>
    /// <para>Purpose: Each new message restarts the interval and selects its tab.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 24 seconds are left again and the new side is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NewWordsRestartTheTimeAndChooseTheirTab()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], NoStandings).Tick(20d);
        Assert.Equal(4d, window.Left, 6);

        window = window.Show(Sides, [Says(4, "Attack")], NoStandings);

        Assert.Equal(24d, window.Left);
        Assert.Equal(Seat(4), window.Tabs.Selected);
        Assert.Equal([false, true, true], window.Tabs.Tabs.Select(tab => tab.Enabled));
    }

    /// <summary>24 seconds pass.</summary>
    /// <remarks>
    /// <para>Purpose: The window is dismissed by the timer, and the next words build the tabs again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: It is shut, and the next words open it with only their own tab on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWindowClosesWhenTheTimeIsUsedUp()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], NoStandings).Tick(23.9d);
        Assert.True(window.Open);

        window = window.Tick(0.2d);
        Assert.False(window.Open);

        window = window.Show(Sides, [Says(2, "Again")], NoStandings);
        Assert.Equal([true, false, false], window.Tabs.Tabs.Select(tab => tab.Enabled));
    }

    /// <summary>The player clicks an enabled tab after 10 seconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference restarts the interval on a click.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 24 seconds are left, and a click on a tab that is off changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClickOnATabRestartsTheTime()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold"), Says(4, "Go")], NoStandings).Tick(10d);

        MessageWindowModel clicked = window.Choose(Seat(3));

        Assert.Equal(24d, clicked.Left);
        Assert.Equal(Seat(3), clicked.Tabs.Selected);
        Assert.Same(clicked, clicked.Choose(Seat(2)));
    }

    /// <summary>The player closes it.</summary>
    /// <remarks>
    /// <para>Purpose: The next words build the tabs again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A shut window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCloseButtonShutsTheWindow()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], NoStandings);

        Assert.False(MessageWindowModel.Shut.Open);
        Assert.Empty(MessageWindowModel.Shut.Tabs.Tabs);
        Assert.True(window.Open);
    }

    /// <summary>Side 2 is out on turn 5 and side 3 speaks.</summary>
    /// <remarks>
    /// <para>Purpose: A reason for silence enables the tab with one line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Side 2's tab is on with `Knocked out on turn 5.`, and side 3 is chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSideTellsWhenItWasKnockedOut()
    {
        var standings = new Dictionary<SeatId, SeatStanding> { [Seat(2)] = new(CommanderPhase.Out, 5, null) };

        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], standings);

        Assert.Equal("Knocked out on turn 5.", window.Tabs.Tabs[0].Absence);
        Assert.Equal(Seat(3), window.Tabs.Selected);
    }

    /// <summary>Every reason the port gives.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording, with the turn when it is known.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentence of each reason, and none for a side that is planning, ready or built in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachReasonForSilenceHasItsSentence()
    {
        Assert.Equal("Knocked out on turn 5.", AbsenceText.Line(new SeatStanding(CommanderPhase.Out, 5, null), false));
        Assert.Equal("Knocked out.", AbsenceText.Line(new SeatStanding(CommanderPhase.Out, null, null), false));
        Assert.Equal("No commander model is set.", AbsenceText.Line(new SeatStanding(CommanderPhase.BuiltIn, null, null) { NoModel = true }, false));
        Assert.Equal("No reply in time on turn 4, so its standing orders ran instead.", AbsenceText.Line(new SeatStanding(CommanderPhase.TimedOut, null, 4), false));
        Assert.Equal("No reply in time, so its standing orders ran instead.", AbsenceText.Line(new SeatStanding(CommanderPhase.TimedOut, null, null), false));
        Assert.Equal("No new consult was required, so its standing orders still apply.", AbsenceText.Line(new SeatStanding(CommanderPhase.StandingOrders, null, null), false));
        Assert.Equal("The consult failed.", AbsenceText.Line(new SeatStanding(CommanderPhase.Ready, null, null) { ConsultFailed = true }, false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.Planning, null, null), false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.Ready, null, null), false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.BuiltIn, null, null), false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.StandingOrders, null, null), true));
    }

    /// <summary>A built-in commander and a commander that spoke.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted side has nothing to say, and that is not an error.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Its tab is off and has no line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBuiltInCommandersTabStaysOff()
    {
        var standings = new Dictionary<SeatId, SeatStanding> { [Seat(4)] = new(CommanderPhase.BuiltIn, null, null) };

        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold")], standings);

        Assert.False(window.Tabs.Tabs[2].Enabled);
        Assert.Null(window.Tabs.Tabs[2].Absence);
    }

    /// <summary>Side 3 speaks and side 2 is consulted and says nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A consult that ends without words leaves the tab off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Side 2's tab is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideThatSaidNothingKeepsItsTabOff()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show(Sides, [Says(3, "Hold"), Says(2, null)], new Dictionary<SeatId, SeatStanding> { [Seat(2)] = new(CommanderPhase.Ready, null, null) });

        Assert.False(window.Tabs.Tabs[0].Enabled);
        Assert.True(window.Tabs.Tabs[0].ConsultedWithoutProse);
    }

    /// <summary>Six AI sides and no human.</summary>
    /// <remarks>
    /// <para>Purpose: An observer sees every side in side order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six tabs, and words from the sixth choose its tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAllAiMatchHasATabForEverySide()
    {
        (SeatId, string)[] six = [.. Enumerable.Range(1, 6).Select(number => (Seat(number), "S" + number))];

        MessageWindowModel window = MessageWindowModel.Shut.Show(six, [Says(6, "Hold")], NoStandings);

        Assert.Equal(6, window.Tabs.Tabs.Length);
        Assert.Equal(Seat(6), window.Tabs.Selected);
    }

    /// <summary>Two humans and two AI sides: only the AI sides are given.</summary>
    /// <remarks>
    /// <para>Purpose: A human has no commander words, and each human's window has its own opponents.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two tabs, in side order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeveralHumansGetNoTabForAnotherHuman()
    {
        MessageWindowModel window = MessageWindowModel.Shut.Show([(Seat(4), "Four"), (Seat(3), "Three")], [Says(4, "Hold")], NoStandings);

        Assert.Equal([3, 4], window.Tabs.Tabs.Select(tab => tab.Seat.Number));
    }
}
