using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Commanders;

/// <summary>The watcher of one seat's model commander.</summary>
/// <remarks>
/// <para>Purpose: Hands what a consultation writes and spends to the status board under the seat's number.</para>
/// <para>When to use: Made with each model seat that the host builds.</para>
/// <para>Expected outcome: Thread safe, because the board is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="seat">The seat.</param>
/// <param name="board">The board.</param>
internal sealed class SeatWatcher(SeatId seat, CommanderStatusBoard board) : IConsultWatcher
{
    /// <summary>Writes a line under the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The activity log.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The line is in the news queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="isError">Whether it is an error.</param>
    public void LineWritten(string line, bool isError) => board.Line(seat, line, isError);

    /// <summary>Adds a cost to the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The cost readout.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The seat's cost goes up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cost">The cost.</param>
    public void CallFinished(double? cost) => board.AddCost(seat, cost);

    /// <summary>Counts a tool use for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: The tool group counts.</para>
    /// <para>When to use: Through <see cref="IConsultWatcher"/>.</para>
    /// <para>Expected outcome: The group's count goes up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groupId">The group.</param>
    public void ToolUsed(string groupId) => board.ToolUsed(seat, groupId);
}
