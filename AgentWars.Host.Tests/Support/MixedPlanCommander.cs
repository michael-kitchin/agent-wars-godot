using System.Collections.Concurrent;
using AgentWars.Core.Commanders;
using AgentWars.Core.Orders;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Support;

/// <summary>A commander whose plan holds legal and illegal rows together.</summary>
/// <remarks>
/// <para>Purpose: Proves the host drops bad rows one by one and keeps the good ones.</para>
/// <para>When to use: Pass it to a harness of AI seats.</para>
/// <para>Expected outcome: Each seat plans one legal move, a second move for the same unit, a move for a unit it does not have, a cancel of an order it never gave, and an edit that is null. <see cref="Legal"/> holds the legal move of each seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MixedPlanCommander : ICommander
{
    /// <summary>The legal move each seat planned.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that the legal row was kept.</para>
    /// <para>When to use: Written by <see cref="PlanAsync"/> on the first turn, read after the match.</para>
    /// <para>Expected outcome: One entry for each seat consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConcurrentDictionary<SeatId, UnitMove> Legal { get; } = new();

    /// <summary>Plans the mixed rows.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ICommander"/> for the drop test.</para>
    /// <para>When to use: Only the commander pool calls it.</para>
    /// <para>Expected outcome: A plan with one good move and four bad rows.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The map.</param>
    /// <param name="cancellationToken">The token, ignored.</param>
    public Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
    {
        UnitMove legal = TestPlans.FirstMove(view, map);
        Legal.TryAdd(view.Seat, legal);
        UnitMove again = legal with { To = map.Hexes.Keys.First() };
        var missing = new UnitMove(new UnitId(view.Seats[0].Code, UnitType.Naval, 99), legal.To);
        return Task.FromResult(new CommanderPlan([null!, new CancelOrderEdit(new UnitId(view.Seats[0].Code, UnitType.Naval, 99))], OrderSet.Empty with { Moves = [legal, again, missing] }));
    }
}
