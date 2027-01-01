using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>One tactical piece of a strategic unit.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalSubUnitSnapshot</c>. Its display name is the parent's, and the port reads it from the parent. Its origin is copied from the parent when the battle starts, because the reference's snapshot keeps it and a sub-unit outlives a parent whose row a carrier's loss deletes. The weather tags and tech level follow from the origin.</para>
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

    /// <summary>The steps that the sub-unit has lost to hits.</summary>
    /// <remarks>
    /// <para>Purpose: With step losses on, a sub-unit takes as many hits as a unit of its type.</para>
    /// <para>When to use: When a hit, an estimate or a view reads the sub-unit's strength.</para>
    /// <para>Expected outcome: 0 for an undamaged sub-unit, and always 0 with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }

    /// <summary>Whether the parent is a hired mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isMercenary</c>, for names and for the terrain and origin bonuses.</para>
    /// <para>When to use: When a name or a bonus is worked out.</para>
    /// <para>Expected outcome: The parent's flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMercenary { get; init; }

    /// <summary>Where the parent was born, as it stood when the battle started.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>origin</c> of a sub-unit snapshot. The origin, terrain, weather and tech bonuses read it, so they still work when the parent has left the match.</para>
    /// <para>When to use: Through <see cref="Beats.BattleContext.OriginOf"/>, which falls back to the parent's origin when this is null.</para>
    /// <para>Expected outcome: The parent's origin for a sub-unit made by a battle start, or null for one made by a test or read from an older file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitOrigin? Origin { get; init; }

    /// <summary>Gives the strategic unit that the sub-unit belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the many places that need the parent.</para>
    /// <para>When to use: When the parent's origin, name or losses are read.</para>
    /// <para>Expected outcome: The parent's id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId Parent => Id.Parent;
}
