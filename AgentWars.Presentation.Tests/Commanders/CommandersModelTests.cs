using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the cards, the sentences and the status line of the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference cases of the card chips and the planning status, and adds the built-in commander and the observer.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every chip, sentence and label reads as the reference does, and a built-in card has no cost.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommandersModelTests
{
    /// <summary>The time the tests call now.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Makes a model with the given seats, each led by the built-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: One card for each number, named Side N.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seat numbers.</param>
    /// <returns>The model.</returns>
    private static CommandersModel Seated(params int[] seats) =>
        CommandersModel.Empty.Seated(seats.Select(number => (new SeatId(number), "Side " + number, true)), false, 3);

    /// <summary>Makes a report of a model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A report of the model openai/gpt-4o in the phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    /// <param name="phase">The phase.</param>
    /// <returns>The report.</returns>
    private static CommanderReport Led(int seat, CommanderPhase phase) => new(new SeatId(seat), phase) { Model = "openai/gpt-4o" };

    /// <summary>A planning card shows the clock from when the consultation began.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes Planning 1:05 after 65 seconds.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chip reads Planning 1:05 and the card is not dimmed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlanningCardCountsFromTheTrueStart()
    {
        CommanderCard card = new CommanderCard(new SeatId(2), "Side 2", CommanderPhase.Planning) { Model = "m", PlanningSince = Now - TimeSpan.FromSeconds(65) };
        CommanderCardText text = card.Text(Now);
        Assert.Equal("Planning 1:05", text.Chip);
        Assert.False(text.Dimmed);
        Assert.False(text.SummaryDisabled);
        Assert.Null(text.Detail);
    }

    /// <summary>A planning start outlives the view that clears what waits for a card.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in's seat has no card, and its clock must not be lost at the next order edit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The start stays through a view and goes when the seat stops planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInsPlanningStartSurvivesAView()
    {
        CommandersModel model = CommandersModel.Empty.Report(Led(2, CommanderPhase.Planning) with { PlanningSince = Now });
        model = model.Seated([], false, 4);
        Assert.Equal(Now, model.PlanningStarts[new SeatId(2)]);
        Assert.Empty(model.Report(Led(2, CommanderPhase.Ready)).PlanningStarts);
    }

    /// <summary>Each state of a card has its chip.</summary>
    /// <remarks>
    /// <para>Purpose: Ready, Standing orders and the new Built-in chip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The words match the reference, and the built-in card shows no cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryStateHasItsChip()
    {
        Assert.Equal("Ready", new CommanderCard(new SeatId(1), "A", CommanderPhase.Ready) { Model = "m" }.Text(Now).Chip);
        Assert.Equal("Standing orders", new CommanderCard(new SeatId(1), "A", CommanderPhase.StandingOrders) { Model = "m" }.Text(Now).Chip);
        var builtIn = new CommanderCard(new SeatId(1), "A", CommanderPhase.BuiltIn) { CostUsd = 3d };
        Assert.Equal("Built-in", builtIn.Text(Now).Chip);
        Assert.Equal(string.Empty, builtIn.CostText);
        Assert.Equal("$1.50", new CommanderCard(new SeatId(1), "A", CommanderPhase.Ready) { Model = "m", CostUsd = 1.5 }.CostText);
    }

    /// <summary>The consultation count and thinking time reach the card.</summary>
    /// <remarks>
    /// <para>Purpose: The end-of-match standings read them from the cards.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The card holds the reported values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ConsultationsAndThinkTimeReachTheCard()
    {
        CommandersModel model = Seated(2, 3).Report(Led(2, CommanderPhase.Ready) with { Consultations = 3, ThinkTime = TimeSpan.FromSeconds(125) });

        CommanderCard card = model.Cards.Single(candidate => candidate.Seat == new SeatId(2));
        Assert.Equal((3, TimeSpan.FromSeconds(125)), (card.Consultations, card.ThinkTime));
    }

    /// <summary>A timed-out card says how long it waited.</summary>
    /// <remarks>
    /// <para>Purpose: The reference prints the whole limit when the wait is unknown.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The detail reads No reply in 10:00 of 10:00 on turn 4, and a known wait is printed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutCardNamesTheWaitAndTheTurn()
    {
        var unknown = new CommanderCard(new SeatId(1), "A", CommanderPhase.TimedOut) { Model = "m", TimedOutTurn = 4 };
        Assert.Equal("Timed out", unknown.Text(Now).Chip);
        Assert.Equal("No reply in 10:00 of 10:00 on turn 4. Its standing orders ran instead.", unknown.Text(Now).Detail);
        CommanderCard known = unknown with { Waited = TimeSpan.FromSeconds(125) };
        Assert.Equal("No reply in 2:05 of 10:00 on turn 4. Its standing orders ran instead.", known.Text(Now).Detail);
    }

    /// <summary>A knocked-out card is dimmed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference dims it and disables its summary button.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chip names the turn, and a card with no known turn reads Out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOutCardIsDimmedAndItsButtonIsOff()
    {
        var card = new CommanderCard(new SeatId(1), "A", CommanderPhase.Out) { OutTurn = 6 };
        CommanderCardText text = card.Text(Now);
        Assert.Equal("Out, turn 6", text.Chip);
        Assert.True(text.Dimmed);
        Assert.True(text.SummaryDisabled);
        Assert.Equal("Out", (card with { OutTurn = null }).Text(Now).Chip);
    }

    /// <summary>The clock writes minutes and padded seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports formatCommanderClock.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Zero is 0:00, a negative time is zero, and seconds are cut to whole ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheClockPadsSeconds()
    {
        Assert.Equal("0:00", CommanderCard.Clock(TimeSpan.Zero));
        Assert.Equal("0:07", CommanderCard.Clock(TimeSpan.FromMilliseconds(7999)));
        Assert.Equal("10:00", CommanderCard.Clock(TimeSpan.FromMinutes(10)));
        Assert.Equal("0:00", CommanderCard.Clock(TimeSpan.FromSeconds(-3)));
    }

    /// <summary>The button and the sentence agree.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads Stop with Planning is on for all N commanders, and Start with Planning is off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The count is of the AI sides in the match, as the reference counts them, and the tip says what the button does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheButtonAndTheSentenceFollowPlanning()
    {
        CommandersModel model = Seated(2, 3, 4).Report(Led(2, CommanderPhase.Ready)).Report(Led(3, CommanderPhase.Ready));
        Assert.Equal("Start", model.ToggleLabel);
        Assert.Equal("Planning is off.", model.Sentence);
        CommandersModel on = model.WithPlanning(true);
        Assert.Equal("Stop", on.ToggleLabel);
        Assert.Equal("Planning is on for all 3 commanders.", on.Sentence);
        Assert.Same(on, on.WithPlanning(true));
        Assert.EndsWith("off cancels a plan that is still running.", on.ToggleTip, StringComparison.Ordinal);
        Assert.EndsWith("Give at least one commander an API key and a model first.", Seated(2).ToggleTip, StringComparison.Ordinal);
    }

    /// <summary>Start waits for a model.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves Start off until an active commander has a key and a model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Built-in commanders alone do not enable it, and a knocked-out model does not either.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartNeedsAModelThatStillPlays()
    {
        CommandersModel model = Seated(2, 3);
        Assert.False(model.AnyModel);
        CommandersModel led = model.Report(Led(2, CommanderPhase.StandingOrders));
        Assert.True(led.AnyModel);
        CommandersModel out2 = led.Report(Led(2, CommanderPhase.Out));
        Assert.False(out2.AnyModel);
    }

    /// <summary>The footer label has its three forms.</summary>
    /// <remarks>
    /// <para>Purpose: Ports commanderFooterLabel, with Planning when observing. Ready shows while no model plans.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Off while planning is off and a model could plan, otherwise the counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFooterSaysOffReadyOrPlanning()
    {
        CommandersModel model = Seated(2, 3).Report(Led(2, CommanderPhase.StandingOrders));
        Assert.Equal("Commanders off", model.FooterLabel(0, 2));
        Assert.Equal(CommanderFooterDot.Off, model.Dot);
        CommandersModel on = model.WithPlanning(true);
        Assert.Equal("Commanders ready", on.FooterLabel(2, 2));
        Assert.Equal("Commanders ready", on.FooterLabel(1, 2));
        Assert.Equal(CommanderFooterDot.On, on.Dot);
        CommandersModel planning = on.Report(Led(2, CommanderPhase.Planning));
        Assert.Equal(CommanderFooterDot.Planning, planning.Dot);
        Assert.Equal("Commanders planning · 1 of 2 ready", planning.FooterLabel(1, 2));
        Assert.Equal("Planning · 2 of 4 ready", (planning with { Observing = true }).FooterLabel(2, 4));
    }

    /// <summary>A match of built-in commanders is not off.</summary>
    /// <remarks>
    /// <para>Purpose: They always play, so the footer does not say off.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The label reads Commanders ready with a teal dot and No model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BuiltInCommandersAreNeverOff()
    {
        CommandersModel model = Seated(2, 3);
        Assert.Equal("Commanders ready", model.FooterLabel(2, 2));
        Assert.Equal(CommanderFooterDot.On, model.Dot);
        Assert.Equal("No model", model.ModelName);
        Assert.Equal("Planning is off.", model.Sentence);
    }

    /// <summary>The model name and the cost of the footer.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names one model and the sum of the costs.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One model is named, several are counted, and a knocked-out one does not count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStatusLineNamesTheModelsAndAddsTheCosts()
    {
        CommandersModel model = Seated(2, 3, 4)
            .Report(Led(2, CommanderPhase.Ready) with { CostUsd = 0.5 })
            .Report(Led(3, CommanderPhase.Ready) with { CostUsd = 0.25 });
        Assert.Equal(CommanderTexts.ModelDisplayName("openai/gpt-4o"), model.ModelName);
        Assert.Equal(0.75, model.TotalCost, 3);
        Assert.Equal("$0.75", CommanderCard.Dollars(model.TotalCost));
        CommandersModel other = model.Report(new CommanderReport(new SeatId(4), CommanderPhase.Ready) { Model = "anthropic/claude-sonnet" });
        Assert.Equal("2 models", other.ModelName);
        CommandersModel dropped = other.Report(Led(4, CommanderPhase.Out) with { Model = "anthropic/claude-sonnet" });
        Assert.Equal(CommanderTexts.ModelDisplayName("openai/gpt-4o"), dropped.ModelName);
    }

    /// <summary>The tab header counts the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes N opponents, or N sides, observing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The wording follows whether a human plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSubtitleCountsOpponentsOrSides()
    {
        CommandersModel model = Seated(2, 3, 4);
        Assert.Equal("3 opponents", model.Subtitle);
        Assert.Equal("3 sides, observing", (model with { Observing = true }).Subtitle);
    }

    /// <summary>A seat that is knocked out is out from the turn it was found out.</summary>
    /// <remarks>
    /// <para>Purpose: The chip names the first turn and keeps it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A later view does not move the turn, and a report of Out keeps it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatLeavesThePlayIsOutFromThatTurn()
    {
        CommandersModel model = Seated(2, 3);
        CommandersModel next = model.Seated([(new SeatId(2), "Side 2", false), (new SeatId(3), "Side 3", true)], false, 5);
        Assert.Equal("Out, turn 5", next.Cards[0].Text(Now).Chip);
        CommandersModel later = next.Seated([(new SeatId(2), "Side 2", false), (new SeatId(3), "Side 3", true)], false, 8);
        Assert.Equal("Out, turn 5", later.Cards[0].Text(Now).Chip);
        Assert.Equal("Out, turn 5", later.Report(new CommanderReport(new SeatId(2), CommanderPhase.Out)).Cards[0].Text(Now).Chip);
        Assert.Equal(CommanderPhase.BuiltIn, later.Cards[1].Phase);
    }

    /// <summary>A report changes a card and nothing else, and a seat the view has not named waits.</summary>
    /// <remarks>
    /// <para>Purpose: The name comes from the view, and the host reports before the first view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The name stays, and the report of an unknown seat is applied when a view names the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReportKeepsTheNameAndAnUnknownSeatWaits()
    {
        CommandersModel model = Seated(2);
        CommandersModel changed = model.Report(Led(2, CommanderPhase.Ready));
        Assert.Equal("Side 2", changed.Cards[0].Name);
        Assert.True(changed.Cards[0].ModelLed);
        CommandersModel waiting = model.Report(Led(6, CommanderPhase.Planning));
        Assert.Single(waiting.Cards);
        CommandersModel arrived = waiting.Seated([(new SeatId(2), "Side 2", true), (new SeatId(6), "Side 6", true)], false, 1);
        Assert.Equal(CommanderPhase.Planning, arrived.Cards[1].Phase);
        Assert.Equal("Side 6", arrived.Cards[1].Name);
        Assert.Empty(arrived.Waiting);
        CommandersModel renamed = changed.Seated([(new SeatId(2), "Nina", true)], false, 4);
        Assert.Equal("Nina", renamed.Cards[0].Name);
        Assert.Equal(CommanderPhase.Ready, renamed.Cards[0].Phase);
    }

    /// <summary>While observing, Orders is off and the console is on Command.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables Orders for an observer and moves the console to Commanders.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A folded console stays folded, a click on Orders does nothing, and Start folds with the tab kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheConsoleMovesToCommandWhileObserving()
    {
        ConsoleState state = ConsoleState.Start.Observing(true);
        Assert.True(state.IsFolded);
        Assert.Equal(ConsoleTab.Command, state.Selected);
        Assert.False(ConsoleState.IsEnabled(ConsoleTab.Orders, true));
        Assert.Same(state, state.Click(ConsoleTab.Orders));
        ConsoleState open = state.Click(ConsoleTab.Command);
        Assert.False(open.IsFolded);
        ConsoleState folded = open.Folded();
        Assert.True(folded.IsFolded);
        Assert.Equal(ConsoleTab.Command, folded.Selected);
        Assert.Same(state, state.Observing(true));
        Assert.Equal(ConsoleTab.Command, ConsoleState.Start.Observing(false).Click(ConsoleTab.Command).Selected);
    }
}
