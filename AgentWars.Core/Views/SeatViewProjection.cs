using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>Builds each seat's view where fog is enforced.</summary>
/// <remarks>
/// <para>Purpose: Leaves hidden state out at the place the data is made, so nothing downstream can leak it.</para>
/// <para>When to use: After each state change, once for each seat, before anything is sent or consulted.</para>
/// <para>Expected outcome: A view with the seat's own units and the enemies it sees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatViewProjection
{
    /// <summary>How many cells away an own unit can see an enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the fog rule of the stub game in one place.</para>
    /// <para>When to use: When deciding whether an enemy unit is visible.</para>
    /// <para>Expected outcome: 1, so a unit sees its own cell and the cells beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SightRange = 1;

    /// <summary>Builds the view of the state that one seat may see.</summary>
    /// <remarks>
    /// <para>Purpose: A seat sees its own units, and any enemy within <see cref="SightRange"/> cells of one of them.</para>
    /// <para>When to use: Once for each seat after every resolution, claim or drop.</para>
    /// <para>Expected outcome: An immutable view, in the state's unit order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The whole state, which only the host holds.</param>
    /// <param name="seat">The seat to build the view for.</param>
    public static SeatView ProjectFor(GameState state, SeatId seat)
    {
        GameLog.Debug("Projecting the view of {0} for turn {1}", seat, state.TurnNumber);
        GameUnit[] own = [.. state.Units.Where(unit => unit.Owner == seat)];
        GameUnit[] visible = [.. state.Units.Where(unit =>
            unit.Owner != seat && own.Any(mine => Math.Abs(mine.Cell - unit.Cell) <= SightRange))];
        return new SeatView(seat, state.TurnNumber, state.CellCount, [.. own], [.. visible], state.LastRoll);
    }
}
