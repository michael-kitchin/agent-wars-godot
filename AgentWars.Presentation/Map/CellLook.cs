using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>How one hex looks on the ground.</summary>
/// <remarks>
/// <para>Purpose: The ground color, the territory border's color and presence, the home line's color, and whether the hex is explored or selected. The ground is never tinted. The terrain class picks the ground's material.</para>
/// <para>When to use: One for each cell of a surface, passed to <see cref="CellLookTable.EncodeColors"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct CellLook
{
    /// <summary>The color of the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the ground.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Ground { get; init; }

    /// <summary>The color of the territory border.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the territory border.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Side { get; init; }

    /// <summary>Whether the hex has a territory border.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the hex has a territory border.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasBorder { get; init; }

    /// <summary>Whether the seat has explored the hex. An unexplored hex has a neutral ground and nothing that tells its terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat has explored the hex. An unexplored hex has a neutral ground and nothing that tells its terrain.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Explored { get; init; }

    /// <summary>Whether the hex is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the hex is selected.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Selected { get; init; }

    /// <summary>The color of the dashed line inside a home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the color of the dashed line inside a home hex.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RgbColor Home { get; init; }

    /// <summary>Whether the hex is a home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the hex is a home hex.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasHome { get; init; }

    /// <summary>The terrain class whose material the ground has, or null where the ground is not a class's color: an unexplored hex, the ground off the map, and while T hides the fill.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the terrain class whose material the ground has, or null where the ground is not a class's color: an unexplored hex, the ground off the map, and while T hides the fill.</para>
    /// <para>When to use: Set it when a <see cref="CellLook"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TerrainKind? Terrain { get; init; }
}
