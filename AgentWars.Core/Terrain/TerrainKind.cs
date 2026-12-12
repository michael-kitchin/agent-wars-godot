namespace AgentWars.Core.Terrain;

/// <summary>The kind of ground in a hex or a cell.</summary>
/// <remarks>
/// <para>Purpose: Names the eight kinds that the classifier gives, in alphabetical order of their names, because a tie between kinds goes to the name that sorts first.</para>
/// <para>When to use: Wherever a rule depends on the ground.</para>
/// <para>Expected outcome: One kind for each hex and cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TerrainKind
{
    /// <summary>Ice and snow.</summary>
    /// <remarks>
    /// <para>Purpose: Names the arctic kind.</para>
    /// <para>When to use: When the arctic share is high.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Arctic,

    /// <summary>Land by the sea.</summary>
    /// <remarks>
    /// <para>Purpose: Names the coastal kind.</para>
    /// <para>When to use: When a hex touches water on three or more edges.</para>
    /// <para>Expected outcome: A land kind that ships may reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Coastal,

    /// <summary>Barren land.</summary>
    /// <remarks>
    /// <para>Purpose: Names the desert kind.</para>
    /// <para>When to use: When the barren share is high.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Desert,

    /// <summary>Wooded land.</summary>
    /// <remarks>
    /// <para>Purpose: Names the forest kind.</para>
    /// <para>When to use: When the forest share is high.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Forest,

    /// <summary>Rough high ground.</summary>
    /// <remarks>
    /// <para>Purpose: Names the mountain kind.</para>
    /// <para>When to use: When the ground is rugged or steep and high.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Mountain,

    /// <summary>Open ground.</summary>
    /// <remarks>
    /// <para>Purpose: Names the plains kind.</para>
    /// <para>When to use: When nothing else fits.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Plains,

    /// <summary>Open water.</summary>
    /// <remarks>
    /// <para>Purpose: Names the water kind.</para>
    /// <para>When to use: When a hex is water or has no land data.</para>
    /// <para>Expected outcome: A sea kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Water,

    /// <summary>Marsh by the water.</summary>
    /// <remarks>
    /// <para>Purpose: Names the wetlands kind.</para>
    /// <para>When to use: When a hex touches water on two or fewer edges.</para>
    /// <para>Expected outcome: A land kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Wetlands,
}
