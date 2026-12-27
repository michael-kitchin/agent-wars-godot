namespace AgentWars.Presentation.Build;

/// <summary>Where a build panel stands and which way it faces.</summary>
/// <remarks>
/// <para>Purpose: The panel's place on the ground plane, without its height.</para>
/// <para>When to use: Made by <see cref="PanelGeometry.Place"/>.</para>
/// <para>Expected outcome: A plain value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X of the middle of the board.</param>
/// <param name="Z">The world Z of the middle of the board.</param>
/// <param name="YawDegrees">The board's turn about the vertical axis, which faces it to the camera.</param>
public readonly record struct PanelPlace(double X, double Z, double YawDegrees);
