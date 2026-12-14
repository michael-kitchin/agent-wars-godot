namespace AgentWars.Presentation.Board;

/// <summary>A small picture of the whole map, as plain bytes.</summary>
/// <remarks>
/// <para>Purpose: The painter works on a worker thread, and an engine image made there would have to go through the engine gate. Plain bytes let the main thread make the texture.</para>
/// <para>When to use: Returned by <see cref="MinimapPainter.Paint"/>.</para>
/// <para>Expected outcome: Four bytes for each pixel, row by row from the north, in the order red, green, blue, alpha.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Rgba">The pixels.</param>
public sealed record MinimapImage(int Width, int Height, byte[] Rgba);
