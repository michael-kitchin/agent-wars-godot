using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the Ready button states, the popup placement and the console's tabs.</summary>
/// <remarks>
/// <para>Purpose: Each state of the console command bar and the console's folding is listed in the UX documents.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReadyStateTests
{
    /// <summary>Builds a seat's readiness.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The seat number.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="ready">Whether it is ready.</param>
    /// <param name="out">Whether it is knocked out.</param>
    private static SeatReadiness Seat(int number, SeatKind kind, bool ready = false, bool @out = false) => new(new SeatId(number), kind, ready, @out);

    /// <summary>Builds an input for seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats.</param>
    private static ReadyInput Input(params SeatReadiness[] seats) => new() { Seats = [.. seats], Viewer = new SeatId(1) };

    /// <summary>One human against an AI that has answered shows a plain Ready.</summary>
    /// <remarks>
    /// <para>Purpose: No count shows with one human.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Ready, enabled, no second line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyIsPlainWithOneHuman()
    {
        ReadyState state = ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai, true)));
        Assert.Equal(new ReadyState(ReadyMode.Ready, "Ready", null, true, ReadyPress.SendReady), state);
    }

    /// <summary>With several humans the count shows.</summary>
    /// <remarks>
    /// <para>Purpose: "{ready} of {humans} ready".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The count of humans, leaving out a knocked-out human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeveralHumansShowTheCount()
    {
        Assert.Equal("1 of 3 ready", ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Human, true), Seat(3, SeatKind.Human), Seat(4, SeatKind.Ai, true))).SecondLine);
        Assert.Null(ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Human, false, true), Seat(3, SeatKind.Ai, true))).SecondLine);
    }

    /// <summary>An AI that is thinking disables Ready and shows its wait.</summary>
    /// <remarks>
    /// <para>Purpose: "AI: m:ss (xn)", with one digit of minutes under ten, where the reference shows two (the user's decision, to save room).</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A disabled button with the longest wait and the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThinkingAiDisablesReady()
    {
        ReadyInput input = Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai)) with { Planning = new PlanningClock(2, 75) };
        ReadyState state = ReadyState.Of(input);
        Assert.Equal(ReadyMode.AiThinking, state.Mode);
        Assert.Equal("AI: 1:15 (x2)", state.Label);
        Assert.False(state.IsEnabled);
        Assert.Equal(ReadyPress.None, state.Press);
    }

    /// <summary>The planning clock shows as many digits of minutes as it needs.</summary>
    /// <remarks>
    /// <para>Purpose: One digit under ten minutes and two from ten, with the seconds always two digits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: "AI: 0:00 (x1)", "AI: 9:59 (x1)" and "AI: 10:00 (x3)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, 1, "AI: 0:00 (x1)")]
    [InlineData(599, 1, "AI: 9:59 (x1)")]
    [InlineData(600, 3, "AI: 10:00 (x3)")]
    public void TheClockShowsOneDigitOfMinutesUnderTen(int seconds, int count, string wanted) =>
        Assert.Equal(wanted, ReadyState.AiWait(seconds, count));

    /// <summary>After Ready the button reads Un-ready and counts the seats still planning.</summary>
    /// <remarks>
    /// <para>Purpose: "Waiting on {n}", or the AI wait when only AI seats are left.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both second lines, and a take-back press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyThenWaiting()
    {
        ReadyState humans = ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Human), Seat(3, SeatKind.Ai)));
        Assert.Equal(ReadyMode.Unready, humans.Mode);
        Assert.Equal("Waiting on 2", humans.SecondLine);
        Assert.Equal(ReadyPress.TakeBack, humans.Press);
        ReadyState ai = ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Ai)) with { Planning = new PlanningClock(1, 5) });
        Assert.Equal("AI: 0:05 (x1)", ai.SecondLine);
    }

    /// <summary>A seat that is ready while every other seat is ready too reads Resolving.</summary>
    /// <remarks>
    /// <para>Purpose: The host resolves the turn at once, and the button must never flash Un-ready.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A disabled Ready with no second line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryoneReadyReadsResolving()
    {
        ReadyState state = ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Ai, true)));
        Assert.Equal(new ReadyState(ReadyMode.Resolving, "Ready", null, false, ReadyPress.None), state);
    }

    /// <summary>An observer sees the AI wait while a commander plans.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows "AI: mm:ss (xn)", here "AI: m:ss (xn)", for an observer too, and Ready again once every commander is ready.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A disabled AI label counting the planners, then the enabled Next turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserversSeeTheAiWait()
    {
        ReadyInput planning = new() { Seats = [Seat(1, SeatKind.Ai, true), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai)], Planning = new PlanningClock(2, 7) };
        ReadyState state = ReadyState.Of(planning);
        Assert.Equal(new ReadyState(ReadyMode.AiThinking, "AI: 0:07 (x2)", null, false, ReadyPress.None), state);
        Assert.Equal(ReadyMode.NextTurn, ReadyState.Of(planning with { Seats = [Seat(1, SeatKind.Ai, true), Seat(2, SeatKind.Ai, true)], Planning = PlanningClock.None }).Mode);
    }

    /// <summary>Resolving and playback disable the button and win over the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing can be edited then.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Disabled buttons with their labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ResolvingAndPlaybackAreDisabled()
    {
        ReadyInput input = Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Ai, true));
        Assert.Equal(new ReadyState(ReadyMode.Resolving, "Ready", null, false, ReadyPress.None), ReadyState.Of(input with { IsResolving = true }));
        ReadyState playback = ReadyState.Of(input with { IsResolving = true, PlaybackRunning = true, PlaybackTurn = 4 });
        Assert.Equal("Ready", playback.Label);
        Assert.Null(playback.SecondLine);
        Assert.False(playback.IsEnabled);
    }

    /// <summary>An observer gets Next turn, enabled when every commander still in is ready.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat is never waited on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Disabled while one is planning, enabled after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserversGetNextTurn()
    {
        ReadyInput waiting = new() { Seats = [Seat(1, SeatKind.Ai, true), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai, false, true)], Planning = new PlanningClock(1, 0) };
        Assert.False(ReadyState.Of(waiting).IsEnabled);
        ReadyState done = ReadyState.Of(waiting with { Planning = PlanningClock.None, Seats = [Seat(1, SeatKind.Ai, true), Seat(2, SeatKind.Ai, true), Seat(3, SeatKind.Ai, false, true)] });
        Assert.Equal(new ReadyState(ReadyMode.NextTurn, "Ready", null, true, ReadyPress.NextTurn), done);
    }

    /// <summary>A commander that has not committed but is not planning holds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables Ready only while a commander is planning.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A plain, enabled Ready, and no wait after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleCommanderDoesNotHoldReady()
    {
        Assert.Equal(new ReadyState(ReadyMode.Ready, "Ready", null, true, ReadyPress.SendReady), ReadyState.Of(Input(Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai))));
        Assert.Equal("Waiting on 1", ReadyState.Of(Input(Seat(1, SeatKind.Human, true), Seat(2, SeatKind.Ai))).SecondLine);
    }

    /// <summary>A popup opens beside the click and slides back inside the window.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's anchored popup placement.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The offset corner, then the clamped corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PopupsStayInTheWindow()
    {
        Assert.Equal(new PlanePoint(110, 120), PopupPlacement.Place(new PopupRequest { AnchorX = 100, AnchorY = 110, Width = 200, Height = 100, ViewportWidth = 800, ViewportHeight = 600, Offset = 10 }));
        Assert.Equal(new PlanePoint(600, 500), PopupPlacement.Place(new PopupRequest { AnchorX = 790, AnchorY = 590, Width = 200, Height = 100, ViewportWidth = 800, ViewportHeight = 600, Offset = 10 }));
        Assert.Equal(new PlanePoint(0, 0), PopupPlacement.Place(new PopupRequest { AnchorX = -50, AnchorY = -50, Width = 900, Height = 700, ViewportWidth = 800, ViewportHeight = 600, Offset = 10 }));
    }

    /// <summary>The console folds, unfolds and ignores disabled tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Orders, Reports and Command work, and Orders is off while observing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The fold toggles on the selected tab, and the header words match the document.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheConsoleFolds()
    {
        ConsoleState state = ConsoleState.Start;
        Assert.True(state.IsFolded);
        state = state.Click(ConsoleTab.Orders);
        Assert.False(state.IsFolded);
        Assert.True(state.Click(ConsoleTab.Orders).IsFolded);
        Assert.Same(state, state.Click(ConsoleTab.Players));
        Assert.False(ConsoleState.Start.Click(ConsoleTab.Orders).IsFolded);
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Orders));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Reports));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Command));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Build));
        Assert.False(ConsoleState.IsEnabled(ConsoleTab.Build, observing: true));
        Assert.False(ConsoleState.IsEnabled(ConsoleTab.Players));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Players, players: true));
        Assert.Equal(ConsoleTab.Players, (ConsoleState.Start with { HasPlayers = true }).Click(ConsoleTab.Players).Selected);
        Assert.Equal(ConsoleTab.Orders, ConsoleState.Start.Click(ConsoleTab.Players).Selected);
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Forces));
        Assert.False(ConsoleState.IsEnabled(ConsoleTab.Forces, observing: true));
        Assert.Equal(ConsoleTab.Command, ConsoleState.Start.Click(ConsoleTab.Forces).Observing(true).Selected);
        ConsoleState building = ConsoleState.Start.Click(ConsoleTab.Build);
        Assert.Equal(ConsoleTab.Build, building.Selected);
        Assert.Equal(ConsoleTab.Command, building.Observing(true).Selected);
        Assert.Same(ConsoleState.Start.Observing(false), ConsoleState.Start);
        Assert.Equal("3 queued for turn 7", ConsoleState.OrdersSubtitle(3, 7));
        Assert.Equal("2 queued for beat 3", ConsoleState.OrdersSubtitle(2, 7, 3));
    }
}
