using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the small pictures that a tip draws before its words.</summary>
/// <remarks>
/// <para>Purpose: Electron's tooltips put flags, terrain chips and icons inline. The presentation names them, and this class makes their textures once.</para>
/// <para>When to use: By <see cref="TooltipLayer"/> when it fills a tip.</para>
/// <para>Expected outcome: A cached texture for each icon and flag.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TipPictures
{
    /// <summary>The width of a flag and of a chip, in pixels, as 1.125 em at 12 px.</summary>
    public const int ChipWidth = 14;

    /// <summary>The height of a flag and of a chip, in pixels, as 0.75 em at 12 px.</summary>
    public const int ChipHeight = 9;

    /// <summary>The side of an icon, in pixels, as 1 em at 12 px.</summary>
    public const int IconSize = 12;

    /// <summary>The textures of the icons made so far.</summary>
    private static readonly Dictionary<TipIcon, Texture2D> Made = [];

    /// <summary>The textures of the flags made so far, by upper-case code.</summary>
    private static readonly Dictionary<string, Texture2D> Flags = new(StringComparer.Ordinal);

    /// <summary>The sheet of every flag, loaded with the first flag.</summary>
    private static Texture2D? _flagSheet;

    /// <summary>Gives the texture of an icon.</summary>
    /// <remarks>
    /// <para>Purpose: Chips are drawn here and the other icons are Electron's SVG shapes.</para>
    /// <para>When to use: When a run has an icon.</para>
    /// <para>Expected outcome: A texture, or null for no icon or a missing file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="icon">The icon.</param>
    public static Texture2D? Of(TipIcon icon)
    {
        if (icon == TipIcon.None)
        {
            return null;
        }

        if (Made.TryGetValue(icon, out Texture2D? cached))
        {
            return cached;
        }

        Texture2D? texture = TipIcons.IsSwatch(icon) ? Chip(icon) : TipIcons.UnitPictureOf(icon) is { } unit ? KeptResources.Load<Texture2D>($"res://Assets/Units/{unit}.svg") : Load(TipIcons.AssetOf(icon));
        if (texture is not null)
        {
            Made[icon] = texture;
        }

        return texture;
    }

    /// <summary>Gives the texture of a flag.</summary>
    /// <remarks>
    /// <para>Purpose: A flag is one box of the flag sheet, and an unknown code shows the gray placeholder.</para>
    /// <para>When to use: When a run has a flag code.</para>
    /// <para>Expected outcome: A texture of the box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="atlas">The atlas that names the boxes.</param>
    /// <param name="code">The flag code.</param>
    public static Texture2D Flag(FlagAtlas atlas, string? code)
    {
        string key = code?.ToUpperInvariant() ?? string.Empty;
        if (Flags.TryGetValue(key, out Texture2D? cached))
        {
            return cached;
        }

        _flagSheet ??= KeptResources.Load<Texture2D>("res://Assets/Flags/flags.png");
        FlagBox box = atlas.BoxOf(code);
        var texture = new AtlasTexture { Atlas = _flagSheet, Region = new Rect2(box.X, box.Y, box.Width, box.Height) };
        Flags[key] = texture;
        return texture;
    }

    /// <summary>Loads an icon's picture from the client's icons.</summary>
    /// <remarks>
    /// <para>Purpose: The icons that are not chips are Electron's shapes, kept as files.</para>
    /// <para>When to use: By <see cref="Of"/> for an icon that is not a swatch.</para>
    /// <para>Expected outcome: The texture, or null when the icon has no file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Texture2D? Load(string? file) => file is null ? null : KeptResources.Load<Texture2D>("res://Assets/Icons/" + file);

    /// <summary>Draws a terrain swatch chip.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the chip with the swatch's color inside a light border, and hatches rubble with dark diagonals.</para>
    /// <para>When to use: By <see cref="Of"/> for a swatch icon.</para>
    /// <para>Expected outcome: A new texture the size of a chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImageTexture Chip(TipIcon icon)
    {
        RgbColor fill = TipIcons.SwatchColor(icon);
        var color = new Color(fill.R / 255f, fill.G / 255f, fill.B / 255f);
        var edge = new Color(0xd5 / 255f, 0xde / 255f, 0xea / 255f);
        var hatch = new Color(110f / 255f, 22f / 255f, 18f / 255f);
        Image image = Image.CreateEmpty(ChipWidth, ChipHeight, false, Image.Format.Rgba8);
        for (int y = 0; y < ChipHeight; y++)
        {
            for (int x = 0; x < ChipWidth; x++)
            {
                bool border = x == 0 || y == 0 || x == ChipWidth - 1 || y == ChipHeight - 1;
                bool slash = icon == TipIcon.SwatchRubble && ((x + y) % 4 == 0 || (x - y + ChipHeight) % 4 == 0);
                image.SetPixel(x, y, border ? edge : slash ? hatch : color);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
