namespace AgentWars.Presentation.Names;

/// <summary>How one kind of name is written.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelKindStyle</c>, with the sizes, weights and halos of this client's name table.</para>
/// <para>When to use: Read from <see cref="PlaceNameRules.StyleForView"/>.</para>
/// <para>Expected outcome: Sizes are pixels on the screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SizePx">The text size in pixels.</param>
/// <param name="Weight">The font weight, 400 or 600.</param>
/// <param name="Italic">True for an italic face.</param>
/// <param name="LetterSpacingEm">The space added after each letter, in em.</param>
/// <param name="HaloWidthPx">The width of the halo in pixels.</param>
/// <param name="Uppercase">True when the name is written in capitals.</param>
public sealed record PlaceNameStyle(double SizePx, int Weight, bool Italic, double LetterSpacingEm, double HaloWidthPx, bool Uppercase);
