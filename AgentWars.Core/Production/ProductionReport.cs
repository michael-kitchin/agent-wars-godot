using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>What production did for one seat in one turn.</summary>
/// <remarks>
/// <para>Purpose: Tells a seat what its hexes built, which unit caps stopped it, and which queues paused for the first time.</para>
/// <para>When to use: As the result of the production pass, one for each seat.</para>
/// <para>Expected outcome: An immutable value. Empty counts mean the seat built nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Built">The number of units built, for each type that was built.</param>
/// <param name="CapReached">The unit types whose cap stopped a build, in unit type order.</param>
/// <param name="Fortifications">The number of cells fortified.</param>
/// <param name="CreditsAdded">The credits that Credits items added to the seat's treasury.</param>
/// <param name="NewlyPaused">The queues that paused and were not paused before this turn, in hex order.</param>
public sealed record ProductionReport(
    SeatId Seat,
    ImmutableSortedDictionary<UnitType, int> Built,
    ImmutableArray<UnitType> CapReached,
    int Fortifications,
    int CreditsAdded,
    ImmutableArray<QueuePause> NewlyPaused);
