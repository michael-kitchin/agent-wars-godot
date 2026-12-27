using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>The shapes of the hints that are built in the client: the evergreen tree, the grass tuft and the reed.</summary>
/// <remarks>
/// <para>Purpose: The client makes their meshes from these numbers, and <see cref="HintFootprint"/> reads the same ones to know how far each reaches over the ground.</para>
/// <para>When to use: By the client's mesh builder and by <see cref="HintFootprint"/>.</para>
/// <para>Expected outcome: Shapes about one unit high, before a spot's size.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HintPlantShapes
{
    /// <summary>The rings of the evergreen tree, from the trunk up: the trunk and two tiers of crown.</summary>
    /// <remarks>
    /// <para>Purpose: A tree is three stacked frustums.</para>
    /// <para>When to use: By the mesh builder.</para>
    /// <para>Expected outcome: The sides, the lower height and radius and the upper height and radius of each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<(int Sides, float Low, float LowRadius, float High, float HighRadius)> Evergreen { get; } =
    [
        (5, 0f, 0.06f, 0.3f, 0.05f),
        (6, 0.15f, 0.36f, 0.75f, 0f),
        (6, 0.45f, 0.26f, 1f, 0f),
    ];

    /// <summary>The blades of a grass tuft.</summary>
    /// <remarks>
    /// <para>Purpose: A tuft is a ring of leaning blades.</para>
    /// <para>When to use: By the mesh builder.</para>
    /// <para>Expected outcome: The count, the ring's radius, a blade's width at its foot and how far its tip leans out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (int Count, float Ring, float Width, float Lean) Grass { get; } = (3, 0.1f, 0.09f, 0.25f);

    /// <summary>The blades of a clump of reeds.</summary>
    /// <remarks>
    /// <para>Purpose: A clump is a ring of nearly upright blades.</para>
    /// <para>When to use: By the mesh builder.</para>
    /// <para>Expected outcome: The count, the ring's radius, a blade's width at its foot and how far its tip leans out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (int Count, float Ring, float Width, float Lean) Reed { get; } = (5, 0.12f, 0.07f, 0.1f);
}
