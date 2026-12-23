using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Commanders;

/// <summary>What the Command tab shows of one AI side's commander.</summary>
/// <remarks>
/// <para>Purpose: Its state, what it has cost in this match and what tools it used in the present round of consultations.</para>
/// <para>When to use: Read from a <see cref="CommanderNewsItem"/>.</para>
/// <para>Expected outcome: An immutable value. Costs are in memory only and start again at zero for a new match. The tool counts go to zero when the first commander of a round starts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="State">Where the commander stands.</param>
public sealed record CommanderStatus(SeatId Seat, CommanderState State)
{
    /// <summary>The identifier of the model that leads the seat, or null for the built-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the footer's status line name the model, as the reference's does.</para>
    /// <para>When to use: When showing a commander's card or the status line.</para>
    /// <para>Expected outcome: The model's OpenRouter identifier, never the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>Whether a model leads the seat, with its key and its model.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a model's seat from one that the built-in commander plays.</para>
    /// <para>When to use: Read it for the kind of planning.</para>
    /// <para>Expected outcome: True for a seat whose setup can plan, also while planning is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ModelLed { get; init; }

    /// <summary>When the commander started to plan, while it is planning.</summary>
    /// <remarks>
    /// <para>Purpose: The Command tab shows a clock that runs from here.</para>
    /// <para>When to use: Read it while <see cref="State"/> is Planning.</para>
    /// <para>Expected outcome: Null in every other state. A seat counts as planning from the start of its talk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DateTimeOffset? PlanningSince { get; init; }

    /// <summary>The turn in which the commander timed out.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says in which turn it ran out of time.</para>
    /// <para>When to use: Read it while <see cref="State"/> is TimedOut.</para>
    /// <para>Expected outcome: Null in every other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TimedOutTurn { get; init; }

    /// <summary>How long the commander waited before it timed out.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says how long it waited.</para>
    /// <para>When to use: Read it while <see cref="State"/> is TimedOut.</para>
    /// <para>Expected outcome: Null in every other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? Waited { get; init; }

    /// <summary>What the seat's calls cost in this match, in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: The cost readout of the Command tab.</para>
    /// <para>When to use: Read it with the state.</para>
    /// <para>Expected outcome: Adds up every answered call that reported a cost, talks included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double CostUsd { get; init; }

    /// <summary>How many consultations of the seat finished in this match.</summary>
    /// <remarks>
    /// <para>Purpose: The end-of-match standings show it for each AI seat.</para>
    /// <para>When to use: Read it with the state.</para>
    /// <para>Expected outcome: Counts a consultation that ended in Ready, and one that timed out after its cost rose. A stop, a knockout and a failure that cost nothing before a time-out add none. Starts at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Consultations { get; init; }

    /// <summary>When the seat's last counted consultation finished.</summary>
    /// <remarks>
    /// <para>Purpose: The Players tab shows how long ago it was.</para>
    /// <para>When to use: Read it with <see cref="Consultations"/>.</para>
    /// <para>Expected outcome: Null before the first one counted. It is set where the consultation settles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DateTimeOffset? LastConsultedAt { get; init; }

    /// <summary>How long the seat's model has spent thinking in this match.</summary>
    /// <remarks>
    /// <para>Purpose: The end-of-match standings show it for each AI seat.</para>
    /// <para>When to use: Read it with the state.</para>
    /// <para>Expected outcome: Adds the time from the start of planning to Ready or to a time-out. A player's stop adds none. Starts at zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan ThinkTime { get; init; }

    /// <summary>The tool uses of the present round, by group.</summary>
    /// <remarks>
    /// <para>Purpose: The tool group counts of the Command tab.</para>
    /// <para>When to use: Read it with the state. A missing group counts as zero.</para>
    /// <para>Expected outcome: Empty when the first commander of a round starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<string, int> ToolCounts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Whether the seat has no units left in the battle that it fights.</summary>
    /// <remarks>
    /// <para>Purpose: A party with nothing left on the field is not asked for orders.</para>
    /// <para>When to use: Set while a battle consultation is open.</para>
    /// <para>Expected outcome: False when the seat has units or no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NoUnitsInBattle { get; init; }
}
