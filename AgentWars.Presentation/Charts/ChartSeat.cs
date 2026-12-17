using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Charts;

/// <summary>A side as the charts name it.</summary>
/// <remarks>
/// <para>Purpose: Gives the charts the facts of a seat that they need: its number, whether an AI commander leads it, its display name, its code for the flag, and the turn it left the match. <see cref="OutTurn"/> is <see cref="AgentWars.Core.Outcomes.SeatKnockout.Turn"/>, the turn on which the seat fell. That is the turn that resolved when it fell, so it is also the last turn the seat played, which is what the reference's outTurn means.</para>
/// <para>When to use: One for each seat of the match, in side order, for <see cref="ChartsSnapshot.Seats"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="IsAi">Whether an AI commander plays the seat.</param>
/// <param name="Name">The display name of the side.</param>
/// <param name="Code">The side's code, which picks its flag.</param>
/// <param name="OutTurn">The last turn the seat played, or null while it is in the match.</param>
public sealed record ChartSeat(SeatId Seat, bool IsAi, string Name, SideCode Code, int? OutTurn)
{
    /// <summary>Makes the chart seat of a seat summary.</summary>
    /// <remarks>
    /// <para>Purpose: One place that names a side the way the top bar and the chat name it.</para>
    /// <para>When to use: When a snapshot is built from a view.</para>
    /// <para>Expected outcome: The seat with its name from <see cref="SideNames.Of(GameMap, SeatSummary)"/>.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map, which holds the home regions.</param>
    /// <param name="summary">The seat's summary.</param>
    /// <returns>The chart seat.</returns>
    public static ChartSeat From(GameMap map, SeatSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        return new ChartSeat(summary.Id, summary.Kind == SeatKind.Ai, SideNames.Of(map, summary), summary.Code, summary.Knockout?.Turn);
    }
}
