using System.Collections.Immutable;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Protocol;

/// <summary>What the Command and Players tabs show of each AI commander, for a joined client.</summary>
/// <remarks>
/// <para>Purpose: Tells a client which model leads each AI seat, what it is doing and what it has cost. A joined client has no commander news of its own, because the host runs the commanders.</para>
/// <para>When to use: Sent by the host to every client that holds a seat or observes, when a status changes and at most twice a second, as the current whole to a client that has not had one, and once more just before the end of the match, so that the final costs are complete.</para>
/// <para>Expected outcome: One row for each seat that an AI commander or the stand-in plays, in seat order. It holds no key, prompt, reply, activity line or tool count, and no row for a stand-in that is not playing. Each message replaces the last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The rows.</param>
public sealed record CommanderStatusUpdate(ImmutableArray<CommanderStatusRow> Rows) : HostMessage;

/// <summary>One commander's status in a <see cref="CommanderStatusUpdate"/>.</summary>
/// <remarks>
/// <para>Purpose: The facts of the Command tab's card and of the Players tab's cost column.</para>
/// <para>When to use: Inside the update only.</para>
/// <para>Expected outcome: Durations are in milliseconds, so that no clock of the host reaches a client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that the commander plays.</param>
/// <param name="State">Where the commander stands.</param>
/// <param name="ModelLed">Whether a model leads the seat, and not the built-in commander.</param>
/// <param name="IsStandIn">Whether the seat is the stand-in's, which plays for a player who is away.</param>
/// <param name="CostUsd">What the seat's calls cost in this match, in US dollars.</param>
/// <param name="Consultations">How many consultations of the seat finished in this match.</param>
/// <param name="ThinkMilliseconds">How long the seat's model has spent thinking in this match.</param>
public sealed record CommanderStatusRow(AgentWars.Core.Seats.SeatId Seat, CommanderState State, bool ModelLed, bool IsStandIn, double CostUsd, int Consultations, long ThinkMilliseconds)
{
    /// <summary>The identifier of the model that leads the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the model on the card.</para>
    /// <para>When to use: Read it for a seat that a model leads.</para>
    /// <para>Expected outcome: The model's identifier, never a key. Null for the built-in commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>How long the commander has been planning when the row was made.</summary>
    /// <remarks>
    /// <para>Purpose: The card shows a clock that the client runs on from here.</para>
    /// <para>When to use: Read it while <see cref="State"/> is Planning.</para>
    /// <para>Expected outcome: Null in every other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? PlanningMilliseconds { get; init; }

    /// <summary>How long ago the commander's last consultation finished, when the row was made.</summary>
    /// <remarks>
    /// <para>Purpose: The Players tab says "last consult 0:12 ago". It travels as elapsed time and not as a clock time, because the host's and the client's clocks differ, and the client adds its own elapsed time since the message arrived.</para>
    /// <para>When to use: Read it when the row names a consultation.</para>
    /// <para>Expected outcome: Null before the first consultation counted, and for an older host that does not send it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? LastConsultAgoMilliseconds { get; init; }

    /// <summary>The turn in which the commander timed out.</summary>
    /// <remarks>
    /// <para>Purpose: The card says in which turn it ran out of time.</para>
    /// <para>When to use: Read it while <see cref="State"/> is TimedOut.</para>
    /// <para>Expected outcome: Null in every other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TimedOutTurn { get; init; }

    /// <summary>How long the commander waited before it timed out.</summary>
    /// <remarks>
    /// <para>Purpose: The card says how long it waited.</para>
    /// <para>When to use: Read it while <see cref="State"/> is TimedOut.</para>
    /// <para>Expected outcome: Null in every other state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public long? WaitedMilliseconds { get; init; }

    /// <summary>Whether the seat's setup names a model that is not running, or null for no.</summary>
    /// <remarks>
    /// <para>Purpose: The commander's tab says "No commander model is set." only for a seat that was meant to have a model. A built-in commander is not an error.</para>
    /// <para>When to use: Set by the status feed when it makes the rows.</para>
    /// <para>Expected outcome: True or null. A missing value reads as no.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? NoModel { get; init; }

    /// <summary>Whether the seat has no units left in the battle that it fights, or null for no.</summary>
    /// <remarks>
    /// <para>Purpose: A party with nothing left on the field is not asked for orders, and the tab says "No units left in this battle."</para>
    /// <para>When to use: Set by the status feed while a battle consultation is open.</para>
    /// <para>Expected outcome: True or null. A missing value reads as no.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool? NoUnitsInBattle { get; init; }
}
