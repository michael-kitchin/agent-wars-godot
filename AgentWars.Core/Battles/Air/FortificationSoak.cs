using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The fortified cells of a battle that take a hit for their controller.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>createTacticalFortificationHooks</c>. One hit on a fortified core cell saves the controller's sub-unit once and strips the fortification. A hit on anyone else, or on a margin cell, is not soaked.</para>
/// <para>When to use: One for each phase that can hit a unit: the strikes, the drops and ranged fire.</para>
/// <para>Expected outcome: The state and battle it holds change with each absorbed hit, and the reports list one row for each cell that lost its fortification.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationSoak
{
    /// <summary>The map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hex of a cell.</para>
    /// <para>When to use: By <see cref="Absorb"/>.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly GameMap _map;

    /// <summary>The area of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which cells are core.</para>
    /// <para>When to use: By <see cref="Absorb"/>.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleArea _area;

    /// <summary>The controller of the enclosing hex.</summary>
    /// <remarks>
    /// <para>Purpose: Read once when the soak is made, as the reference does.</para>
    /// <para>When to use: By <see cref="Absorb"/>.</para>
    /// <para>Expected outcome: None when nobody controls the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Owner? _controller;

    /// <summary>The number of hits soaked on each cell.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="Reports"/>.</para>
    /// <para>When to use: By <see cref="Absorb"/> and <see cref="Reports"/>.</para>
    /// <para>Expected outcome: Cells in the order of their first absorbed hit, as the reference's <c>Map</c> keeps them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCell, int> _absorbed = [];

    /// <summary>The cells in the order of their first absorbed hit.</summary>
    /// <remarks>
    /// <para>Purpose: A JavaScript <c>Map</c> lists its keys in insertion order, and the reports follow it.</para>
    /// <para>When to use: By <see cref="Absorb"/> and <see cref="Reports"/>.</para>
    /// <para>Expected outcome: Each absorbed cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<HexCell> _absorbedOrder = [];

    /// <summary>Starts a soak over a state and a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the controller of the enclosing hex once, as the reference does.</para>
    /// <para>When to use: At the start of a phase.</para>
    /// <para>Expected outcome: A soak that has absorbed nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle and its state.</param>
    public FortificationSoak(BattleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _map = context.Map;
        _area = context.Area;
        State = context.State;
        Battle = context.Battle;
        _controller = context.State.Control.TryGetValue(context.Battle.Hex, out Owner owner) ? owner : null;
        GameLog.Debug("Creating the fortification soak of battle {0}, {1} core cells", context.Battle.Id, context.Area.Core.Length);
    }

    /// <summary>The match state with the fortifications that were stripped.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's database after the hits.</para>
    /// <para>When to use: After the phase.</para>
    /// <para>Expected outcome: The state it was given, less the absorbed fortifications.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State { get; private set; }

    /// <summary>Points the soak at a state that other parts of the phase changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's strikes and the soak write one database. The port threads one state, so the soak must read the latest one.</para>
    /// <para>When to use: Before a call that may absorb a hit, after anything else changed the state.</para>
    /// <para>Expected outcome: <see cref="State"/> is the given state, and the absorbed tally is kept.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The latest match state.</param>
    public void Rebase(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        State = state;
    }

    /// <summary>The battle with the fortification owners that are left.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the battle's copy in step with the state.</para>
    /// <para>When to use: After the phase.</para>
    /// <para>Expected outcome: The battle it was given, less the stripped cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battle Battle { get; private set; }

    /// <summary>Tries to soak a hit on a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>absorbHit</c>. True only for the controller of the enclosing hex, on a fortified core cell.</para>
    /// <para>When to use: In place of removing a victim.</para>
    /// <para>Expected outcome: True when the hit was spent and the cell lost its fortification. A second hit on the same cell is not soaked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The owner of the sub-unit that is hit.</param>
    /// <param name="cell">The cell it stands on.</param>
    public bool Absorb(Owner victim, HexCell cell)
    {
        HexCell hex = _map.Profile.Resolutions.StrategicParentCell(cell);
        if (_controller is not { } controller || victim != controller || !_area.IsCore(cell)
            || !State.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified) || !fortified.Contains(cell))
        {
            return false;
        }

        State = State with { FortifiedCells = State.FortifiedCells.SetItem(hex, fortified.Remove(cell)) };
        Battle = Battle with { FortificationOwners = Battle.FortificationOwners.Remove(cell) };
        if (!_absorbed.ContainsKey(cell))
        {
            _absorbedOrder.Add(cell);
        }

        _absorbed[cell] = _absorbed.GetValueOrDefault(cell) + 1;
        GameLog.Debug("A fortified cell soaked a hit for {0}", victim);
        return true;
    }

    /// <summary>Lists the fortifications that were lost, in the order of their first hit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>absorbedReports</c>, with 0 remaining.</para>
    /// <para>When to use: After the phase.</para>
    /// <para>Expected outcome: Empty when nothing was soaked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FortificationReport> Reports() => [.. _absorbedOrder.Select(cell => new FortificationReport(cell, _controller, _absorbed[cell], 0))];
}
