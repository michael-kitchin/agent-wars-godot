using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>What one seat may see of the game. A stand-in for the real rules' view.</summary>
/// <remarks>
/// <para>Purpose: The only game data a client or a commander ever receives. It holds nothing the seat cannot see.</para>
/// <para>When to use: Built by <see cref="SeatViewProjection"/> after each state change, once for each seat.</para>
/// <para>Expected outcome: An immutable value. Compare the arrays' contents, not whole views, because two arrays are equal only when they are the same array.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat the view is for.</param>
/// <param name="TurnNumber">The turn being planned, or the turn after the last one at the end.</param>
/// <param name="CellCount">The length of the line, which is public.</param>
/// <param name="OwnUnits">The seat's own units.</param>
/// <param name="VisibleEnemyUnits">Enemy units within sight of an own unit.</param>
/// <param name="LastRoll">The last die roll, which everyone sees, or null before the first resolution.</param>
public sealed record SeatView(
    SeatId Seat,
    int TurnNumber,
    int CellCount,
    ImmutableArray<GameUnit> OwnUnits,
    ImmutableArray<GameUnit> VisibleEnemyUnits,
    int? LastRoll);
