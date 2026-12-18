using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The orders the player has drafted for the beat on screen.</summary>
/// <remarks>
/// <para>Purpose: Holds marches, shots, strikes, drops and ferries by sub-unit, in the order given, until Ready sends them. A unit keeps one order of each kind, and a strike, a drop and a ferry replace each other, as in the reference's pending lists.</para>
/// <para>When to use: One for each battle on screen, replaced by each change.</para>
/// <para>Expected outcome: An immutable value. Boarding is never held here: it goes through a cargo edit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleDrafts
{
    /// <summary>No orders.</summary>
    public static BattleDrafts Empty { get; } = new();

    /// <summary>The marches, each with the cell the unit is sent to.</summary>
    public ImmutableArray<BeatMove> Moves { get; init; } = [];

    /// <summary>The shots.</summary>
    public ImmutableArray<BeatFire> Ranged { get; init; } = [];

    /// <summary>The air strikes.</summary>
    public ImmutableArray<BeatStrike> Strikes { get; init; } = [];

    /// <summary>The air drops.</summary>
    public ImmutableArray<BeatDrop> Drops { get; init; } = [];

    /// <summary>The ferry flights.</summary>
    public ImmutableArray<BeatFerry> Ferries { get; init; } = [];

    /// <summary>The number of orders.</summary>
    public int Count => Moves.Length + Ranged.Length + Strikes.Length + Drops.Length + Ferries.Length;

    /// <summary>Tells whether the sub-unit has an order.</summary>
    /// <param name="unit">The sub-unit.</param>
    public bool Has(SubUnitId unit) =>
        Moves.Any(order => order.Unit == unit) || Ranged.Any(order => order.Unit == unit) || Strikes.Any(order => order.Unit == unit)
        || Drops.Any(order => order.Unit == unit) || Ferries.Any(order => order.Unit == unit);

    /// <summary>Sets a march, replacing the unit's earlier one.</summary>
    /// <param name="order">The march.</param>
    public BattleDrafts With(BeatMove order) => this with { Moves = [.. Moves.Where(other => other.Unit != order.Unit), order] };

    /// <summary>Sets a shot, replacing the unit's earlier one.</summary>
    /// <param name="order">The shot.</param>
    public BattleDrafts With(BeatFire order) => this with { Ranged = [.. Ranged.Where(other => other.Unit != order.Unit), order] };

    /// <summary>Sets a strike, replacing the unit's strike, drop and ferry.</summary>
    /// <param name="order">The strike.</param>
    public BattleDrafts With(BeatStrike order) => WithoutAirOrders(order.Unit) with { Strikes = [.. WithoutAirOrders(order.Unit).Strikes, order] };

    /// <summary>Sets a drop, replacing the unit's strike, drop and ferry.</summary>
    /// <param name="order">The drop.</param>
    public BattleDrafts With(BeatDrop order) => WithoutAirOrders(order.Unit) with { Drops = [.. WithoutAirOrders(order.Unit).Drops, order] };

    /// <summary>Sets a ferry flight, replacing the unit's strike, drop and ferry.</summary>
    /// <param name="order">The ferry flight.</param>
    public BattleDrafts With(BeatFerry order) => WithoutAirOrders(order.Unit) with { Ferries = [.. WithoutAirOrders(order.Unit).Ferries, order] };

    /// <summary>Takes every order of a unit back.</summary>
    /// <param name="unit">The sub-unit.</param>
    public BattleDrafts Without(SubUnitId unit) => this with
    {
        Moves = [.. Moves.Where(order => order.Unit != unit)],
        Ranged = [.. Ranged.Where(order => order.Unit != unit)],
        Strikes = [.. Strikes.Where(order => order.Unit != unit)],
        Drops = [.. Drops.Where(order => order.Unit != unit)],
        Ferries = [.. Ferries.Where(order => order.Unit != unit)],
    };

    /// <summary>Takes the marches of some units back.</summary>
    /// <remarks>
    /// <para>Purpose: A cargo edit changes where a unit is, so its march no longer fits.</para>
    /// <para>When to use: After a cargo edit.</para>
    /// <para>Expected outcome: The drafts with no march for those units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    public BattleDrafts WithoutMarches(IReadOnlySet<SubUnitId> units) => this with { Moves = [.. Moves.Where(order => !units.Contains(order.Unit))] };

    /// <summary>Drops the orders of units that are gone from the battle.</summary>
    /// <param name="view">The newest view of the battle.</param>
    public BattleDrafts Pruned(AgentWars.Core.Views.BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        HashSet<SubUnitId> present = [.. view.Units.Select(row => SubUnitId.TryParse(row.Id)).OfType<SubUnitId>()];
        return this with
        {
            Moves = [.. Moves.Where(order => present.Contains(order.Unit))],
            Ranged = [.. Ranged.Where(order => present.Contains(order.Unit))],
            Strikes = [.. Strikes.Where(order => present.Contains(order.Unit))],
            Drops = [.. Drops.Where(order => present.Contains(order.Unit))],
            Ferries = [.. Ferries.Where(order => present.Contains(order.Unit))],
        };
    }

    /// <summary>Keeps only the rest of the marches that are longer than one beat.</summary>
    /// <remarks>
    /// <para>Purpose: After a beat resolves, a march that did not reach its end goes on in the next beat as an order the player can cancel. Shots, strikes, drops and ferries do not.</para>
    /// <para>When to use: When a new beat arrives.</para>
    /// <para>Expected outcome: Drafts that hold only the continuations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="continuations">The rest of each longer march.</param>
    public static BattleDrafts AfterBeat(IEnumerable<BeatMove> continuations)
    {
        ArgumentNullException.ThrowIfNull(continuations);
        return new BattleDrafts { Moves = [.. continuations] };
    }

    /// <summary>Makes the orders that Ready sends.</summary>
    /// <remarks>
    /// <para>Purpose: Fills every list except boardings, and never sets the exit flag, which does nothing in a battle with a human.</para>
    /// <para>When to use: When the player presses Ready.</para>
    /// <para>Expected outcome: The orders of the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatOrders ToBeatOrders() => new(Moves, Ranged, Strikes, Drops, Ferries, [], false);

    /// <summary>Takes back the air orders of a unit that another air order replaces.</summary>
    /// <param name="unit">The unit.</param>
    private BattleDrafts WithoutAirOrders(SubUnitId unit) => this with
    {
        Strikes = [.. Strikes.Where(order => order.Unit != unit)],
        Drops = [.. Drops.Where(order => order.Unit != unit)],
        Ferries = [.. Ferries.Where(order => order.Unit != unit)],
    };
}
