using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>A strategic unit that a tactical battle removed.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>DestroyedBattleParent</c>: the units the strategic update names without asking which die destroyed them, kept as the roster knew them before the delete.</para>
/// <para>When to use: In the list that a battle keeps and that ending it returns.</para>
/// <para>Expected outcome: An immutable value. Its flag facts (origin, formed turn) come from the unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit as it was before it was deleted.</param>
/// <param name="DisplayName">The base display name, with no side prefix.</param>
public sealed record DestroyedBattleParent(MatchUnit Unit, string DisplayName)
{
    /// <summary>The strategic unit id.</summary>
    /// <remarks>
    /// <para>Purpose: De-duplicates the list, since a parent deleted twice is listed once.</para>
    /// <para>When to use: When a list is merged.</para>
    /// <para>Expected outcome: The unit's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId Id => Unit.Id;

    /// <summary>The side that owned the unit.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses which loss section receives the line.</para>
    /// <para>When to use: When the list is grouped.</para>
    /// <para>Expected outcome: The owner at the moment of the delete.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner Owner => Unit.Owner;

    /// <summary>The strategic hex the unit occupied.</summary>
    /// <remarks>
    /// <para>Purpose: Fog: a seat lists an enemy unit only when this hex was visible.</para>
    /// <para>When to use: When the list is filtered for a seat.</para>
    /// <para>Expected outcome: The hex before the delete.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Hex => Unit.Cell;
}
