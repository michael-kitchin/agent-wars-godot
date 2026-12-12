namespace AgentWars.Core.Terrain;

/// <summary>The terrain categories that movement and cover rules tell apart.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>TacticalMovementCategory</c>. Stored terrain kinds are mapped onto these by <see cref="TerrainCategories.FromTerrainKind"/>.</para>
/// <para>When to use: As the key of any rule that depends on terrain.</para>
/// <para>Expected outcome: Eight categories.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TacticalMovementCategory
{
    /// <summary>Open land, and the category of any unknown kind.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>plains</c>, and the fallback that keeps an unknown kind from failing.</para>
    /// <para>When to use: For the kinds <c>plains</c> and <c>land</c>, any unknown kind, and an empty kind whose parent is not water.</para>
    /// <para>Expected outcome: No cover from the terrain itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Plains,

    /// <summary>Forest, which gives cover.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>forests</c>, the only terrain that also hides a target from the air.</para>
    /// <para>When to use: For the kinds <c>forest</c> and <c>forests</c>.</para>
    /// <para>Expected outcome: Cover of 2 against ground and naval fire, and 1 against air strikes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Forests,

    /// <summary>Mountain, which gives cover.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>mountains</c>.</para>
    /// <para>When to use: For the kinds <c>mountain</c> and <c>mountains</c>.</para>
    /// <para>Expected outcome: Cover of 2 against ground and naval fire, and none against air strikes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Mountains,

    /// <summary>Wetland, which gives light cover.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>wetlands</c>.</para>
    /// <para>When to use: For the kinds <c>wetland</c> and <c>wetlands</c>.</para>
    /// <para>Expected outcome: Cover of 1 against ground and naval fire, and none against air strikes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Wetlands,

    /// <summary>Desert.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>desert</c>.</para>
    /// <para>When to use: For the kind <c>desert</c>.</para>
    /// <para>Expected outcome: No cover from the terrain itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Desert,

    /// <summary>Arctic land.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>arctic</c>.</para>
    /// <para>When to use: For the kind <c>arctic</c>.</para>
    /// <para>Expected outcome: No cover from the terrain itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Arctic,

    /// <summary>Coast, where land meets water.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>coastal</c>, kept apart from open water and from inland terrain.</para>
    /// <para>When to use: For the kind <c>coastal</c>.</para>
    /// <para>Expected outcome: No cover from the terrain itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Coastal,

    /// <summary>Open water.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>water</c>.</para>
    /// <para>When to use: For the kind <c>water</c>, and for an empty kind whose parent is <c>water</c>, <c>sea</c> or <c>ocean</c>.</para>
    /// <para>Expected outcome: No cover from the terrain itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Water,
}
