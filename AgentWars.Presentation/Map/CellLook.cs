namespace AgentWars.Presentation.Map;

/// <summary>How one hex looks on the ground.</summary>
/// <remarks>
/// <para>Purpose: The ground color, the territory border's color and presence, the home line's color, and whether the hex is explored or selected. The ground is never tinted.</para>
/// <para>When to use: One for each cell of a surface, passed to <see cref="CellLookTable.Encode"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ground">The color of the ground.</param>
/// <param name="Side">The color of the territory border.</param>
/// <param name="Tint">Whether the hex has a territory border, 1 for yes and 0 for no.</param>
/// <param name="Explored">Whether the seat has explored the hex. An unexplored hex has a neutral ground and nothing that tells its terrain.</param>
/// <param name="Selected">Whether the hex is selected.</param>
/// <param name="Home">The color of the dashed line inside a home hex.</param>
/// <param name="HasHome">Whether the hex is a home hex.</param>
public readonly record struct CellLook(RgbColor Ground, RgbColor Side, double Tint, bool Explored, bool Selected, RgbColor Home = default, bool HasHome = false);
