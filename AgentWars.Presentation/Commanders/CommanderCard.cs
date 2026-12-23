using System.Globalization;
using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>One commander's card on the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Holds what the host reported about an AI seat and turns it into the card's words, as the reference's <c>commanderCardPresentation</c> does. The built-in commander is new, so its chip reads "Built-in".</para>
/// <para>When to use: By <see cref="CommandersModel"/>, one for each AI seat.</para>
/// <para>Expected outcome: An immutable value. A card with no model reports no cost.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Name">The name shown for the seat, which is its nickname or its short home name.</param>
/// <param name="Phase">What the commander is doing.</param>
public sealed record CommanderCard(SeatId Seat, string Name, CommanderPhase Phase)
{
    /// <summary>The words of the card's button: the model, the reasoning effort and the doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: The button shows the same label as the new-game rows, "Select Model" when the seat has no model.</para>
    /// <para>When to use: Set by <see cref="CommandersModel.WithSummary"/> when the client knows the seat's choices.</para>
    /// <para>Expected outcome: "Select Model" until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Summary { get; init; } = CommanderTexts.NoModelButton;

    /// <summary>The identifier of the model that leads the seat, or null for the built-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: Names the model in the footer's status line.</para>
    /// <para>When to use: By <see cref="CommandersModel.ModelName"/>.</para>
    /// <para>Expected outcome: Null while the built-in commander plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>When the running consultation began, which is the true start of the wait.</summary>
    /// <remarks>
    /// <para>Purpose: The clock of a planning card counts from it.</para>
    /// <para>When to use: While <see cref="Phase"/> is Planning.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DateTimeOffset? PlanningSince { get; init; }

    /// <summary>The turn of the last time-out.</summary>
    /// <remarks>
    /// <para>Purpose: A timed-out card names the turn it ran on.</para>
    /// <para>When to use: While <see cref="Phase"/> is TimedOut.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TimedOutTurn { get; init; }

    /// <summary>How long the model was waited for before it timed out.</summary>
    /// <remarks>
    /// <para>Purpose: Fills "No reply in {m:ss} of {m:ss}".</para>
    /// <para>When to use: While <see cref="Phase"/> is TimedOut.</para>
    /// <para>Expected outcome: Null when unknown, and the card then prints the whole limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? Waited { get; init; }

    /// <summary>The turn the seat was knocked out on.</summary>
    /// <remarks>
    /// <para>Purpose: An out card names the turn.</para>
    /// <para>When to use: While <see cref="Phase"/> is Out.</para>
    /// <para>Expected outcome: Null when the turn is not known, and the chip then reads "Out".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? OutTurn { get; init; }

    /// <summary>What the seat's model has cost this match, in dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Shown on the card and summed in the footer.</para>
    /// <para>When to use: Always read through <see cref="CostText"/> or <see cref="CommandersModel.TotalCost"/>.</para>
    /// <para>Expected outcome: Zero for the built-in commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double CostUsd { get; init; }

    /// <summary>How many consultations of the seat finished this match.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in the end-of-match standings.</para>
    /// <para>When to use: Read it with the card.</para>
    /// <para>Expected outcome: Zero before the first consultation finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Consultations { get; init; }

    /// <summary>How long the seat's model has spent thinking this match.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in the end-of-match standings.</para>
    /// <para>When to use: Read it with the card.</para>
    /// <para>Expected outcome: Zero before the first consultation finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan ThinkTime { get; init; }

    /// <summary>Whether a model leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a model's seat from the built-in commander's.</para>
    /// <para>When to use: By Start's rule and by the cost column.</para>
    /// <para>Expected outcome: True when <see cref="Model"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ModelLed => Model is not null;

    /// <summary>Whether the seat still plays.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat counts for neither Start nor the footer.</para>
    /// <para>When to use: By <see cref="CommandersModel"/>.</para>
    /// <para>Expected outcome: False only while <see cref="Phase"/> is Out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Active => Phase != CommanderPhase.Out;

    /// <summary>Writes a time as minutes and seconds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatCommanderClock</c>: whole seconds, seconds padded to two digits.</para>
    /// <para>When to use: For the planning clock and the time-out line.</para>
    /// <para>Expected outcome: "0:07", "10:00". A negative time is zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="time">The time.</param>
    /// <returns>The text.</returns>
    public static string Clock(TimeSpan time)
    {
        int total = Math.Max(0, (int)Math.Floor(time.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:00}");
    }

    /// <summary>Writes a cost as dollars.</summary>
    /// <remarks>
    /// <para>Purpose: The card and the footer use the same format, with two decimals, as the reference does.</para>
    /// <para>When to use: For a card's cost and the footer's sum.</para>
    /// <para>Expected outcome: "$0.00", "$12.35".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dollars">The amount.</param>
    /// <returns>The text.</returns>
    public static string Dollars(double dollars) => string.Create(CultureInfo.InvariantCulture, $"${Math.Max(0d, dollars):0.00}");

    /// <summary>The card's cost as text.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in commander has no cost to show.</para>
    /// <para>When to use: By the card's row.</para>
    /// <para>Expected outcome: Empty for the built-in commander, and dollars otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CostText => ModelLed ? Dollars(CostUsd) : string.Empty;

    /// <summary>Gives the words of the card.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>commanderCardPresentation</c>, with the built-in commander's chip added.</para>
    /// <para>When to use: Once a second for a planning card, and after each change.</para>
    /// <para>Expected outcome: Out wins over everything. Planning shows the clock from <see cref="PlanningSince"/>. A timed-out card adds the detail line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="now">The time now.</param>
    /// <returns>The chip, the detail and the flags.</returns>
    public CommanderCardText Text(DateTimeOffset now) => Phase switch
    {
        CommanderPhase.Out => new CommanderCardText(OutTurn is { } turn ? string.Create(CultureInfo.InvariantCulture, $"Out, turn {turn}") : "Out", null, true, true),
        CommanderPhase.Planning => new CommanderCardText("Planning " + Clock(PlanningSince is { } since ? now - since : TimeSpan.Zero), null, false, false),
        CommanderPhase.TimedOut => new CommanderCardText("Timed out", TimedOutDetail(), false, false),
        CommanderPhase.StandingOrders => new CommanderCardText("Standing orders", null, false, false),
        CommanderPhase.BuiltIn => new CommanderCardText("Built-in", null, false, false),
        _ => new CommanderCardText("Ready", null, false, false),
    };

    /// <summary>Writes the line under a timed-out card.</summary>
    /// <remarks>
    /// <para>Purpose: Says how long the model was waited for and that its standing orders ran.</para>
    /// <para>When to use: By <see cref="Text"/>.</para>
    /// <para>Expected outcome: "No reply in 10:00 of 10:00 on turn 4. Its standing orders ran instead."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The line.</returns>
    private string TimedOutDetail() =>
        string.Create(CultureInfo.InvariantCulture, $"No reply in {Clock(Waited is { } waited && waited > TimeSpan.Zero ? waited : Consultation.MaxWallClock)} of {Clock(Consultation.MaxWallClock)} on turn {TimedOutTurn ?? 0}. Its standing orders ran instead.");

    /// <summary>Whether the seat names a model that is not running.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says "No commander model is set."</para>
    /// <para>When to use: While the host reports it.</para>
    /// <para>Expected outcome: False when missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NoModel { get; init; }

    /// <summary>Whether the seat has no units left in the battle it fights.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says "No units left in this battle."</para>
    /// <para>When to use: While the host reports it.</para>
    /// <para>Expected outcome: False when missing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NoUnitsInBattle { get; init; }
}
