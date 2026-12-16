using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>One tactical piece of a strategic unit.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalSubUnitSnapshot</c>. Its display name, origin, weather tags and tech level are the parent's, and the port reads them from the parent when it needs them.</para>
/// <para>When to use: In <see cref="Battle.SubUnits"/>.</para>
/// <para>Expected outcome: Plain data. A sub-unit stands on one tactical cell and may sit on a carrier.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The sub-unit's id.</param>
/// <param name="Owner">The seat or Neutral that owns the parent.</param>
/// <param name="Type">The parent's unit type.</param>
/// <param name="Cell">The tactical cell that the sub-unit stands on.</param>
public sealed record SubUnit(SubUnitId Id, Owner Owner, UnitType Type, HexCell Cell)
{
    /// <summary>The sub-unit of a carrier that this sub-unit rides on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>embarkedOnSubUnitId</c>.</para>
    /// <para>When to use: When boarding, landing and ferries are resolved.</para>
    /// <para>Expected outcome: Null for a sub-unit that rides on nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SubUnitId? EmbarkedOn { get; init; }

    /// <summary>Whether the parent is a hired mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isMercenary</c>, for names and for the terrain and origin bonuses.</para>
    /// <para>When to use: When a name or a bonus is worked out.</para>
    /// <para>Expected outcome: The parent's flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMercenary { get; init; }

    /// <summary>Gives the strategic unit that the sub-unit belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the many places that need the parent.</para>
    /// <para>When to use: When the parent's origin, name or losses are read.</para>
    /// <para>Expected outcome: The parent's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId Parent => Id.Parent;
}
