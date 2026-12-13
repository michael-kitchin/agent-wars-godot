namespace AgentWars.Presentation.Map;

/// <summary>How one hex looks on the ground.</summary>
/// <remarks>
/// <para>Purpose: The ground color, the color and strength of the side's tint, and whether the hex is fogged or selected.</para>
/// <para>When to use: One for each cell of a surface, passed to <see cref="CellLookTable.Encode"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ground">The color of the ground.</param>
/// <param name="Side">The color of the side that holds the hex.</param>
/// <param name="Tint">The strength of the side's tint from 0 to 1, with 0 for no side.</param>
/// <param name="Fogged">Whether the hex is under fog.</param>
/// <param name="Selected">Whether the hex is selected.</param>
public readonly record struct CellLook(RgbColor Ground, RgbColor Side, double Tint, bool Fogged, bool Selected);
