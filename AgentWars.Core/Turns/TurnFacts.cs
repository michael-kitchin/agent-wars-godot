using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>The facts of a turn that a commander's events read.</summary>
/// <remarks>
/// <para>Purpose: Ported from the fields that the reference puts on the result of a turn and that its consultation policy and after-turn rules read: who fought, who lost units, every unit removed, infrastructure destroyed and who marched. Only seats that a model leads have rows.</para>
/// <para>When to use: Returned with every resolved turn. The match file keeps it as <c>consult_basis</c>, and it never reaches a client.</para>
/// <para>Expected outcome: An immutable value. A seat with nothing to report still has an entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Combatants">The units that fought, for each led seat, in the reference's order.</param>
/// <param name="Removed">Every unit removed in the turn, except those lost on an air drop.</param>
/// <param name="RemovedBySeat">The removed units of each led seat.</param>
/// <param name="Destroyed">The infrastructure destroyed, missiles first and then air strikes.</param>
/// <param name="Marched">Whether each led seat marched or crossed a hex. It includes a led seat that the turn itself knocks out, as the reference reads its roster before the knockouts.</param>
/// <param name="Observed">Whether, for each led seat, another seat marched, ferried, struck, dropped, fired a missile at it or killed a unit.</param>
public sealed record TurnFacts(
    ImmutableDictionary<SeatId, ImmutableArray<UnitId>> Combatants,
    ImmutableArray<UnitId> Removed,
    ImmutableDictionary<SeatId, ImmutableArray<UnitId>> RemovedBySeat,
    ImmutableArray<InfrastructureEvent> Destroyed,
    ImmutableDictionary<SeatId, bool> Marched,
    ImmutableDictionary<SeatId, bool> Observed)
{
    /// <summary>The facts of a turn with nothing in them.</summary>
    /// <remarks>
    /// <para>Purpose: What a scripted match and a turn without led seats return.</para>
    /// <para>When to use: When no seat is led.</para>
    /// <para>Expected outcome: No rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TurnFacts Empty { get; } = new(
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>>.Empty,
        [],
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>>.Empty,
        [],
        ImmutableDictionary<SeatId, bool>.Empty,
        ImmutableDictionary<SeatId, bool>.Empty);
}
