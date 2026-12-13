namespace AgentWars.Presentation.Style;

/// <summary>The rectangle of one flag in the flag picture.</summary>
/// <remarks>
/// <para>Purpose: Tells the client which part of <c>flags.png</c> to draw for a unit's origin, with no engine type.</para>
/// <para>When to use: Returned by <see cref="FlagAtlas.BoxOf"/>.</para>
/// <para>Expected outcome: A value that compares by its four numbers, in pixels of the picture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width of the box.</param>
/// <param name="Height">The height of the box.</param>
public readonly record struct FlagBox(int X, int Y, int Width, int Height);
