using System.Collections.Concurrent;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander whose every row is illegal.</summary>
/// <remarks>
/// <para>Purpose: Proves illegal plans count as no plan, so units stay where they were.</para>
/// <para>When to use: Pass it to a harness of AI seats.</para>
/// <para>Expected outcome: Each seat plans a move to a hex far beyond its range and a dismissal of a unit that is not a mercenary. <see cref="Start"/> holds each seat's own units on the first turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class IllegalCommander : ICommander
{
    /// <summary>The cell of each own unit as the seat first saw it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare the final cells with the starting ones.</para>
    /// <para>When to use: Written on the first turn, read after the match.</para>
    /// <para>Expected outcome: One entry for each seat consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentDictionary<SeatId, IReadOnlyList<OwnUnit>> Start { get; } = new();

    /// <summary>Plans illegal rows.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ICommander"/> for the illegal plan test.</para>
    /// <para>When to use: Only the commander pool calls it.</para>
    /// <para>Expected outcome: A plan with one bad move and one bad edit.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The map.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
    {
        Start.TryAdd(view.Seat, view.Own.Units);
        OwnUnit unit = view.Own.Units[0];
        var far = map.Hexes.Keys.First(cell => AgentWars.Core.Geometry.HexLines.Distance(unit.Cell, cell) is > 3);
        return Task.FromResult(new CommanderPlan([new DismissMercenaryEdit(unit.Id)], OrderSet.Empty with { Moves = [new UnitMove(unit.Id, far)] }));
    }
}
