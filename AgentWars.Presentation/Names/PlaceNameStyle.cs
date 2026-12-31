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
/// <param name="Heavy">True for a name that is read over city blocks: it is drawn heavier than the other names and its halo is opaque.</param>
public sealed record PlaceNameStyle(double SizePx, int Weight, bool Italic, double LetterSpacingEm, double HaloWidthPx, bool Uppercase, bool Heavy = false)
{
    /// <summary>Gives the opacity of this name's halo.</summary>
    /// <remarks>
    /// <para>Purpose: A heavy name has an opaque halo, so that a gray block under it does not show through.</para>
    /// <para>When to use: When a label's colors are set.</para>
    /// <para>Expected outcome: 1 for a heavy name, the ink's opacity for the rest.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null ink.</para>
    /// </remarks>
    /// <param name="ink">The ink of the name.</param>
    public double HaloOpacity(PlaceNameInk ink)
    {
        ArgumentNullException.ThrowIfNull(ink);
        return Heavy ? 1.0 : ink.HaloOpacity;
    }
}
