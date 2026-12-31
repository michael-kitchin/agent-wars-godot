using System.Collections.Concurrent;
using AgentWars.Presentation.Names;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The fonts of the place names and the measuring of their text.</summary>
/// <remarks>
/// <para>Purpose: Noto Sans in three faces (400, 400 italic and 600), each with its latin-ext file as a fallback and the system's fonts after that, as Electron's font list ends. A <see cref="FontVariation"/> for each face and letter spacing gives the spacing in whole pixels at twice the style's size.</para>
/// <para>When to use: Made once, on the main thread, by the layer of names. <see cref="Of"/> and <see cref="Width"/> may be called from a worker.</para>
/// <para>Expected outcome: Fonts that the labels use, and text widths in screen pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NameFonts
{
    /// <summary>The folder of the font files.</summary>
    /// <remarks>
    /// <para>Purpose: The six files of the reference.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A resource path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Folder = "res://Assets/Fonts/noto-sans-";

    /// <summary>How much heavier than its file each face is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Only the 400 and 600 faces ship, so the names gain weight from the font's own embolden setting, about one weight step.</para>
    /// <para>When to use: By <see cref="Of"/>, for drawing and for measuring alike.</para>
    /// <para>Expected outcome: 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float Embolden = 0.5f;

    /// <summary>How much heavier than its file a heavy name is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: State and city names are read over city blocks, so they are about a weight step heavier again (<see cref="PlaceNameStyle.Heavy"/>).</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 0.9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float HeavyEmbolden = 0.9f;

    /// <summary>The faces, by weight and italic.</summary>
    /// <remarks>
    /// <para>Purpose: The base of each variation.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Three faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(int Weight, bool Italic), FontFile> _faces = [];

    /// <summary>The variations made so far.</summary>
    /// <remarks>
    /// <para>Purpose: One variation for each face and spacing.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: A handful of entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentDictionary<(int Weight, bool Italic, int Spacing, bool Heavy), FontVariation> _variations = new();

    /// <summary>The widths measured so far.</summary>
    /// <remarks>
    /// <para>Purpose: A name is measured once for each style, not for each frame.</para>
    /// <para>When to use: By <see cref="Width"/>.</para>
    /// <para>Expected outcome: Grows with the names seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentDictionary<(string Text, int Weight, bool Italic, int Size, int Spacing, bool Heavy), double> _widths = new();

    /// <summary>Loads the six font files.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the latin-ext file as the fallback of each latin face.</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: The three faces, ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NameFonts()
    {
        foreach ((int weight, bool italic, string file) in new[] { (400, false, "400-normal"), (400, true, "400-italic"), (600, false, "600-normal") })
        {
            FontFile face = KeptResources.Load<FontFile>($"{Folder}latin-{file}.woff2");
            FontFile extra = KeptResources.Load<FontFile>($"{Folder}latin-ext-{file}.woff2");
            face.Fallbacks = [extra];
            _faces[(weight, italic)] = face;
        }
    }

    /// <summary>Gives the font of a style.</summary>
    /// <remarks>
    /// <para>Purpose: The face of the style's weight and slant, with its letter spacing.</para>
    /// <para>When to use: When a label's style is set, and by <see cref="Width"/>.</para>
    /// <para>Expected outcome: A shared font variation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The style.</param>
    public Font Of(PlaceNameStyle style)
    {
        int spacing = NameTextSize.LetterSpacing(style);
        // Every face is drawn heavier than its file, so a name reads over relief with a thin halo, at the owner's request.
        return _variations.GetOrAdd((style.Weight, style.Italic, spacing, style.Heavy), key => new FontVariation { BaseFont = _faces[(key.Weight, key.Italic)], SpacingGlyph = key.Spacing, VariationEmbolden = key.Heavy ? HeavyEmbolden : Embolden });
    }

    /// <summary>Measures a text in screen pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The placement needs each name's width. The font draws at twice the style's size, so half of the measured width is the width on the screen.</para>
    /// <para>When to use: By the placement, on a worker.</para>
    /// <para>Expected outcome: The width, with the letter spacing included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    public double Width(string text, PlaceNameStyle style)
    {
        int size = NameTextSize.FontSize(style);
        (string, int, bool, int, int, bool) key = (text, style.Weight, style.Italic, size, NameTextSize.LetterSpacing(style), style.Heavy);
        return _widths.GetOrAdd(key, _ => Of(style).GetStringSize(text, HorizontalAlignment.Left, -1f, size).X / NameTextSize.Scale);
    }
}
