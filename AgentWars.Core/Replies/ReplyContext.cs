using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>What the reader of a reply needs to know about the match.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>CoordinateContext</c> and the state snapshot the reference passes to <c>parseOrdersResponse</c>: the map's two-character codes, the units the seat may see, whether this is a battle, and whether the production group is on.</para>
/// <para>When to use: Built once for each reply, from the commander's view.</para>
/// <para>Expected outcome: A value that reading never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Codes">The map's hex codes.</param>
/// <param name="Units">The units the seat may see. A unit the view hides is not found.</param>
/// <param name="Tactical">True in a battle, where standing orders, operations, missiles and the posture are not read.</param>
/// <param name="ProductionEnabled">True when the production tool group is on.</param>
public sealed record ReplyContext(MapCodes Codes, ImmutableArray<MatchUnit> Units, bool Tactical, bool ProductionEnabled)
{
    /// <summary>Whether the reply may carry decisions about agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementsEnabled</c> for the reply reader.</para>
    /// <para>When to use: Read by the reply reader.</para>
    /// <para>Expected outcome: True while agreements are in play for a strategic consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AgreementDecisions { get; init; }

    /// <summary>Finds a unit by the ID the model wrote.</summary>
    /// <remarks>
    /// <para>Purpose: <c>state.units.find((unit) =&gt; unit.id === id)</c>.</para>
    /// <para>When to use: For a ranged target and for the ship of a transport move.</para>
    /// <para>Expected outcome: The unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID as written.</param>
    public MatchUnit? Find(string id) => Units.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), id, StringComparison.Ordinal));

    /// <summary>The area of the battle that the reply belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: In a battle a two-character code names a cell of the battle's own area, not a hex of the map.</para>
    /// <para>When to use: Set for a battle consultation, left null otherwise.</para>
    /// <para>Expected outcome: <see cref="Cell"/> reads this area's codes when it is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleArea? Area { get; init; }

    /// <summary>The sub-units of the battle that the reply belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged target may be written as a sub-unit ID, which has to resolve to that unit's cell.</para>
    /// <para>When to use: Set for a battle consultation, left empty otherwise.</para>
    /// <para>Expected outcome: Read by <see cref="CellOfUnit"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> SubUnits { get; init; } = [];

    /// <summary>Reads a hex code the model wrote.</summary>
    /// <remarks>
    /// <para>Purpose: One place that picks the battle's codes or the map's.</para>
    /// <para>When to use: For every code in a reply.</para>
    /// <para>Expected outcome: The cell, or null when the code is not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The code as written.</param>
    public HexCell? Cell(string? code) => Area is { } area ? area.TryCell(code) : Codes.TryCell(code);

    /// <summary>Finds the cell of a unit by the ID the model wrote.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged target or air strike target given as a unit ID.</para>
    /// <para>When to use: When a row names a unit and no hex.</para>
    /// <para>Expected outcome: The cell of the sub-unit in a battle, otherwise of the unit the seat sees, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID as written.</param>
    public HexCell? CellOfUnit(string id) => Area is not null
        ? SubUnits.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), id, StringComparison.Ordinal))?.Cell
        : Find(id)?.Cell;
}
