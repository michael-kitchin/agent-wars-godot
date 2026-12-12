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
    Plains,

    /// <summary>Forest, which gives cover.</summary>
    Forests,

    /// <summary>Mountain, which gives cover.</summary>
    Mountains,

    /// <summary>Wetland, which gives light cover.</summary>
    Wetlands,

    /// <summary>Desert.</summary>
    Desert,

    /// <summary>Arctic land.</summary>
    Arctic,

    /// <summary>Coast, where land meets water.</summary>
    Coastal,

    /// <summary>Open water.</summary>
    Water,
}
