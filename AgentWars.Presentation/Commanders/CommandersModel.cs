using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>What the Commanders tab and the footer's status line show.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>commanderPlanningStatus.ts</c> and the card list. The client feeds it the view's AI seats and the host's reports, and the tab and the footer read their words from it.</para>
/// <para>When to use: One value for each running match, replaced by its own methods.</para>
/// <para>Expected outcome: An immutable value. The built-in commander has a card with no cost, and a match with no model has the sentence "Planning is off." and a disabled Start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CommandersModel
{
    /// <summary>A model with no seats, before the first view.</summary>
    public static CommandersModel Empty { get; } = new();

    /// <summary>One card for each AI seat, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The tab's list.</para>
    /// <para>When to use: By the tab.</para>
    /// <para>Expected outcome: Empty before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderCard> Cards { get; init; } = [];

    /// <summary>Reports about seats that no view has named yet.</summary>
    /// <remarks>
    /// <para>Purpose: The host reports each commander's state before the first view arrives, and the card of a seat is made only when a view names it. The latest report of each seat waits here.</para>
    /// <para>When to use: Read only by <see cref="Seated"/>.</para>
    /// <para>Expected outcome: Empty once every reported seat has a card.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<SeatId, CommanderReport> Waiting { get; init; } = ImmutableDictionary<SeatId, CommanderReport>.Empty;

    /// <summary>When each planning commander started.</summary>
    /// <remarks>
    /// <para>Purpose: The clock of the Ready button and the seat chips. It is kept apart from the cards and <see cref="Waiting"/>, which each view rebuilds or clears, so that a stand-in's clock is not lost at the next order edit.</para>
    /// <para>When to use: Read by seat.</para>
    /// <para>Expected outcome: An entry for each seat whose last report said that it is planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<SeatId, DateTimeOffset> PlanningStarts { get; init; } = ImmutableDictionary<SeatId, DateTimeOffset>.Empty;

    /// <summary>Whether planning is on for the models.</summary>
    /// <remarks>
    /// <para>Purpose: The button reads Stop while it is on.</para>
    /// <para>When to use: Read from the host each frame.</para>
    /// <para>Expected outcome: False until a start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn { get; init; }

    /// <summary>Whether no human seat plays.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the subtitle and the footer's planning label.</para>
    /// <para>When to use: Set with the seats.</para>
    /// <para>Expected outcome: False when a human plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Observing { get; init; }

    /// <summary>The turn that the latest view shows.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is found out is out from this turn.</para>
    /// <para>When to use: Set with the seats.</para>
    /// <para>Expected outcome: Zero before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turn { get; init; }

    /// <summary>Whether a seat that still plays has a model, which is when Start can be used.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves Start disabled until an active commander has both a key and a model. A model-led seat here has both.</para>
    /// <para>When to use: By the Start button.</para>
    /// <para>Expected outcome: False for built-in commanders only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnyModel => Cards.Any(card => card.ModelLed && card.Active);

    /// <summary>Whether the host holds a setup that can plan, even if no card shows a model yet.</summary>
    /// <remarks>
    /// <para>Purpose: A change made after a seat's orders for the turn are in counts from the next turn, so its card keeps its old chip until then, but Start must not stay off.</para>
    /// <para>When to use: Read from the host each frame.</para>
    /// <para>Expected outcome: False until a model and a key are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WantsModel { get; init; }

    /// <summary>Whether Start can be used.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves Start off until a commander has a key and a model.</para>
    /// <para>When to use: By the Start button.</para>
    /// <para>Expected outcome: True when a seat that plays shows a model, or the host holds a setup that can plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStart => AnyModel || WantsModel;

    /// <summary>The label of the planning button.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>planningToggleLabel</c>.</para>
    /// <para>When to use: By the button.</para>
    /// <para>Expected outcome: "Stop" while planning is on, otherwise "Start".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ToggleLabel => PlanningOn ? "Stop" : "Start";

    /// <summary>Whether Start or Stop can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Start needs a side with a model and a key. Stop stays pressable while planning is on, because the host owns the switch and the client cannot force it off.</para>
    /// <para>When to use: By the tab.</para>
    /// <para>Expected outcome: True while planning is on or can start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ToggleEnabled => CanStart || PlanningOn;

    /// <summary>The tip of Start and Stop.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>runButtonTooltipText</c>: the disabled button says what it needs, and the enabled one what On and Off do.</para>
    /// <para>When to use: By the tab, each time the button is drawn.</para>
    /// <para>Expected outcome: One of the reference's two sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ToggleTip => ToggleEnabled
        ? "Turn planning on or off for every commander. On can hold Ready while a commander is planning; off cancels a plan that is still running."
        : "Turn planning on or off for every commander. Give at least one commander an API key and a model first.";

    /// <summary>The sentence beside the button.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>commanderPlanningSentence</c>. As in the reference, the count is of the AI sides still in the match, at least one.</para>
    /// <para>When to use: By the tab.</para>
    /// <para>Expected outcome: "Planning is on for all 2 commanders." or "Planning is off."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Sentence => PlanningOn ? "Planning is on for all " + Math.Max(1, Cards.Count(card => card.Active)).ToString(CultureInfo.InvariantCulture) + " commanders." : "Planning is off.";

    /// <summary>The tab's subtitle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's header reads "{n} opponents", or "{n} sides, observing" when no human plays.</para>
    /// <para>When to use: By the console's header.</para>
    /// <para>Expected outcome: The count is of the AI cards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Subtitle => Cards.Length.ToString(CultureInfo.InvariantCulture) + (Observing ? " sides, observing" : " opponents");

    /// <summary>What every model has cost this match, in dollars.</summary>
    /// <remarks>
    /// <para>Purpose: The footer's cost.</para>
    /// <para>When to use: By the footer.</para>
    /// <para>Expected outcome: The sum of the cards' costs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double TotalCost => Cards.Sum(card => card.CostUsd);

    /// <summary>The name of the model on the footer's status line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names its one selected model. Each seat has its own here, so one model is named, and several are counted.</para>
    /// <para>When to use: By the footer.</para>
    /// <para>Expected outcome: "No model" for built-in commanders only, the model's name for one, and "3 models" for several different ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ModelName
    {
        get
        {
            List<string> names = [.. Cards.Where(card => card.ModelLed && card.Active).Select(card => CommanderTexts.ModelDisplayName(card.Model)).Distinct(StringComparer.Ordinal)];
            return names.Count switch
            {
                0 => "No model",
                1 => names[0],
                _ => names.Count.ToString(CultureInfo.InvariantCulture) + " models",
            };
        }
    }

    /// <summary>The colour of the footer's dot.</summary>
    /// <remarks>
    /// <para>Purpose: Grey while planning is off, rose while a commander plans, otherwise teal.</para>
    /// <para>When to use: By the footer.</para>
    /// <para>Expected outcome: Built-in commanders alone give teal, as they always play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderFooterDot Dot => IsOff ? CommanderFooterDot.Off : Cards.Any(card => card.Phase == CommanderPhase.Planning) ? CommanderFooterDot.Planning : CommanderFooterDot.On;

    /// <summary>Whether planning is off while a model could plan.</summary>
    /// <remarks>
    /// <para>Purpose: The footer says "Commanders off" then. A match with only built-in commanders is never off, because they always play.</para>
    /// <para>When to use: By <see cref="Dot"/> and <see cref="FooterLabel"/>.</para>
    /// <para>Expected outcome: True when planning is off and a model leads a seat that plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOff => !PlanningOn && CanStart;

    /// <summary>The footer's label.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>commanderFooterLabel</c>.</para>
    /// <para>When to use: By the footer.</para>
    /// <para>Expected outcome: "Commanders off", "Commanders ready" while no model plans, or the planning label with the counts while one does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ready">How many active seats are ready.</param>
    /// <param name="active">How many seats still play.</param>
    /// <returns>The label.</returns>
    public string FooterLabel(int ready, int active)
    {
        if (IsOff)
        {
            return "Commanders off";
        }

        if (Cards.All(card => card.Phase != CommanderPhase.Planning))
        {
            return "Commanders ready";
        }

        return (Observing ? "Planning" : "Commanders planning") + " \u00b7 " + ready.ToString(CultureInfo.InvariantCulture) + " of " + active.ToString(CultureInfo.InvariantCulture) + " ready";
    }

    /// <summary>Gives the model the seats of the latest view.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the names and the order of the cards, makes a card for a new seat, and marks a seat that is no longer in play as out from this turn.</para>
    /// <para>When to use: On every view.</para>
    /// <para>Expected outcome: A card keeps what the host reported about it. A new card is the built-in commander's until a report comes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The AI seats, with their names, in seat order, and whether each still plays.</param>
    /// <param name="observing">Whether no human plays.</param>
    /// <param name="turn">The turn of the view.</param>
    /// <returns>The model.</returns>
    public CommandersModel Seated(IEnumerable<(SeatId Id, string Name, bool Plays)> seats, bool observing, int turn)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ImmutableArray<CommanderCard>.Builder cards = ImmutableArray.CreateBuilder<CommanderCard>();
        foreach ((SeatId id, string name, bool plays) in seats)
        {
            CommanderCard? known = Cards.FirstOrDefault(old => old.Seat == id);
            CommanderCard card = (known ?? new CommanderCard(id, name, CommanderPhase.BuiltIn)) with { Name = name };
            if (known is null && Summaries.TryGetValue(id, out string? summary))
            {
                card = card with { Summary = summary };
            }

            if (known is null && Waiting.TryGetValue(id, out CommanderReport? waiting))
            {
                card = Reported(card, waiting);
            }

            if (!plays && card.Phase != CommanderPhase.Out)
            {
                card = Out(card, turn);
            }

            cards.Add(card);
        }

        return this with { Cards = cards.ToImmutable(), Observing = observing, Turn = turn, Waiting = Waiting.Clear() };
    }

    /// <summary>Applies a report of the host.</summary>
    /// <remarks>
    /// <para>Purpose: A card follows its commander.</para>
    /// <para>When to use: For each report that arrives.</para>
    /// <para>Expected outcome: The card of the seat takes the phase, the model, the clock, the time-out and the cost. A report of a seat that no view has named waits in <see cref="Waiting"/> until the first view makes its card.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="report">The report.</param>
    /// <returns>The model.</returns>
    public CommandersModel Report(CommanderReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        ImmutableDictionary<SeatId, DateTimeOffset> starts = report is { Phase: CommanderPhase.Planning, PlanningSince: { } since }
            ? PlanningStarts.SetItem(report.Seat, since)
            : PlanningStarts.Remove(report.Seat);
        int index = -1;
        for (int at = 0; at < Cards.Length && index < 0; at++)
        {
            index = Cards[at].Seat == report.Seat ? at : -1;
        }

        if (index < 0)
        {
            return this with { Waiting = Waiting.SetItem(report.Seat, report), PlanningStarts = starts };
        }

        CommanderCard old = Cards[index];
        CommanderCard card = Reported(old, report);
        if (report.Phase == CommanderPhase.Out)
        {
            card = Out(card with { OutTurn = old.OutTurn }, Turn);
        }

        return this with { Cards = Cards.SetItem(index, card), PlanningStarts = starts };
    }

    /// <summary>Copies a report onto a card.</summary>
    /// <remarks>
    /// <para>Purpose: One place says which facts of a report a card takes.</para>
    /// <para>When to use: By <see cref="Report"/> and <see cref="Seated"/>.</para>
    /// <para>Expected outcome: The card has the report's phase, model, clock, time-out and cost, and keeps its name and out turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="card">The card.</param>
    /// <param name="report">The report.</param>
    /// <returns>The card.</returns>
    private static CommanderCard Reported(CommanderCard card, CommanderReport report) => card with
    {
        Phase = report.Phase,
        Model = report.Model,
        PlanningSince = report.PlanningSince,
        TimedOutTurn = report.TimedOutTurn,
        Waited = report.Waited,
        CostUsd = report.CostUsd,
        Consultations = report.Consultations,
        ThinkTime = report.ThinkTime,
        NoModel = report.NoModel,
        NoUnitsInBattle = report.NoUnitsInBattle,
    };

    /// <summary>Sets the words of a card's button.</summary>
    /// <remarks>
    /// <para>Purpose: The button names what the seat is set to, and follows each change.</para>
    /// <para>When to use: When the match starts, and after each change of a commander.</para>
    /// <para>Expected outcome: The card of the seat shows the text. A seat with no card is left alone, and the text is kept until the card exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="text">The button's words.</param>
    /// <returns>The model.</returns>
    public CommandersModel WithSummary(SeatId seat, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ImmutableArray<CommanderCard> cards = [.. Cards.Select(card => card.Seat == seat ? card with { Summary = text } : card)];
        return this with { Cards = cards, Summaries = Summaries.SetItem(seat, text) };
    }

    /// <summary>The button words given before a seat had a card.</summary>
    /// <remarks>
    /// <para>Purpose: The client knows a seat's choices before the first view makes its card.</para>
    /// <para>When to use: Read only by <see cref="Seated"/>.</para>
    /// <para>Expected outcome: One entry for each seat given a summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<SeatId, string> Summaries { get; init; } = ImmutableDictionary<SeatId, string>.Empty;

    /// <summary>Says whether planning is on.</summary>
    /// <remarks>
    /// <para>Purpose: The host owns the switch, and the client reads it.</para>
    /// <para>When to use: Each frame, with the host's value.</para>
    /// <para>Expected outcome: The same model when nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether planning is on.</param>
    /// <returns>The model.</returns>
    public CommandersModel WithPlanning(bool on) => on == PlanningOn ? this : this with { PlanningOn = on };

    /// <summary>Says whether the host holds a setup that can plan.</summary>
    /// <remarks>
    /// <para>Purpose: Start follows the host's own count of models, which a change takes at once.</para>
    /// <para>When to use: Each frame, with the host's value.</para>
    /// <para>Expected outcome: The same model when nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">Whether a seat has a model and a key.</param>
    /// <returns>The model.</returns>
    public CommandersModel WithModelWanted(bool wanted) => wanted == WantsModel ? this : this with { WantsModel = wanted };

    /// <summary>Marks a card as out, from the turn that it was first found out.</summary>
    /// <remarks>
    /// <para>Purpose: "Out, turn N" names the first turn that the seat was out.</para>
    /// <para>When to use: By <see cref="Seated"/> and <see cref="Report"/>.</para>
    /// <para>Expected outcome: The turn is kept once it is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="card">The card.</param>
    /// <param name="turn">The turn it is found out on.</param>
    /// <returns>The card.</returns>
    private static CommanderCard Out(CommanderCard card, int turn) => card with { Phase = CommanderPhase.Out, PlanningSince = null, OutTurn = card.OutTurn ?? (turn > 0 ? turn : null) };
}
