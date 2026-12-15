using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Relations;

/// <summary>One AI side's stance toward one other side, as it stood at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Gives a chart the stance of each commander turn by turn, where the match keeps only the latest one.</para>
/// <para>When to use: Recorded by <see cref="RelationsRecorder"/> at each turn boundary.</para>
/// <para>Expected outcome: An immutable value. The reason of the stance is not kept, because no chart shows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The commander's seat.</param>
/// <param name="Toward">The side the stance is about.</param>
/// <param name="TurnNumber">The turn that ended.</param>
/// <param name="Stance">The stance in force.</param>
/// <param name="ReportedTurn">The turn on which the commander last reported the stance.</param>
public sealed record StanceEntry(SeatId Seat, SeatId Toward, int TurnNumber, Stance Stance, int ReportedTurn)
{
    /// <summary>The trust score of the stance, when the commander gave one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the score for a chart.</para>
    /// <para>When to use: Read by a chart.</para>
    /// <para>Expected outcome: A number from 0 to the maximum, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Trust { get; init; }

    /// <summary>The threat score of the stance, when the commander gave one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the score for a chart.</para>
    /// <para>When to use: Read by a chart.</para>
    /// <para>Expected outcome: A number from 0 to the maximum, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Threat { get; init; }
}
