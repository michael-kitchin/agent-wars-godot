namespace AgentWars.Presentation.Surface;

/// <summary>A kind of small model that stands on the ground to show its terrain.</summary>
/// <remarks>
/// <para>Purpose: Names each hint of the map's look: evergreen or deciduous trees on forest, dunes and rocks on desert, grass tufts on plains, ice floes on arctic ground and reeds on wetlands, and the blocks of urban cells in a match.</para>
/// <para>When to use: By <see cref="HintKinds"/> and <see cref="HintPlacement"/>, and by the client when it builds the models.</para>
/// <para>Expected outcome: The values below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HintKind
{
    /// <summary>A conical evergreen tree: a short trunk and two stacked cones, in a forest outside the tropics.</summary>
    Tree,

    /// <summary>A dune: a low ridge, all of a hex facing one wind direction.</summary>
    Dune,

    /// <summary>A rock: a squashed, uneven double pyramid.</summary>
    Rock,

    /// <summary>A tuft of grass: three thin, leaning blades.</summary>
    GrassTuft,

    /// <summary>An ice floe: a flat slab with an uneven top.</summary>
    IceFloe,

    /// <summary>A reed: five thin blades.</summary>
    Reed,

    /// <summary>A small block that stands on a standing urban cell of a match.</summary>
    Block,

    /// <summary>The broken remains of an urban block on a cell that lost its city.</summary>
    Rubble,

    /// <summary>A deciduous tree: a round crown on a short dark trunk, in a forest between the tropics (<see cref="ForestTrees"/>).</summary>
    DeciduousTree,
}
