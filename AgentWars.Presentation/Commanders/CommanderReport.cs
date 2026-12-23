using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>What the host reported about one commander.</summary>
/// <remarks>
/// <para>Purpose: The client's copy of a host status, so this project never references the host. It holds no name, which only the view knows.</para>
/// <para>When to use: By the client, when a status arrives from the host, and by <see cref="CommandersModel.Report"/>.</para>
/// <para>Expected outcome: An immutable value. The model is the identifier, never the key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Phase">What the commander is doing.</param>
public sealed record CommanderReport(SeatId Seat, CommanderPhase Phase)
{
    /// <summary>The identifier of the model that leads the seat, or null for the built-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: Names the model in the footer.</para>
    /// <para>When to use: Copied to <see cref="CommanderCard.Model"/>.</para>
    /// <para>Expected outcome: Null for the built-in commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>When the running consultation began.</summary>
    /// <remarks>
    /// <para>Purpose: The planning clock counts from it.</para>
    /// <para>When to use: While planning.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DateTimeOffset? PlanningSince { get; init; }

    /// <summary>The turn of a time-out, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Printed on a timed-out card.</para>
    /// <para>When to use: While timed out.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? TimedOutTurn { get; init; }

    /// <summary>How long the model was waited for before a time-out.</summary>
    /// <remarks>
    /// <para>Purpose: Printed on a timed-out card.</para>
    /// <para>When to use: While timed out.</para>
    /// <para>Expected outcome: Null when unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan? Waited { get; init; }

    /// <summary>What the model has cost this match, in dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Printed on the card and summed in the footer.</para>
    /// <para>When to use: Always.</para>
    /// <para>Expected outcome: Zero before the first call.</para>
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
