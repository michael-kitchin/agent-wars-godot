namespace AgentWars.Presentation.Names;

/// <summary>The size of the view that names are placed in, in pixels.</summary>
/// <remarks>
/// <para>Purpose: The reference passes <c>{ width, height }</c>. Names keep 24 pixels from its edge.</para>
/// <para>When to use: In every placement call.</para>
/// <para>Expected outcome: The window's size on the screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct PlaceNameView(double Width, double Height);
