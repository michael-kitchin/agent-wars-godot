using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Small icons drawn in code for the interface.</summary>
/// <remarks>
/// <para>Purpose: The chevrons, the cross and the check mark of the panels and check boxes need no image files. Each icon is a white line drawing with soft edges, so a control can tint it.</para>
/// <para>When to use: Ask for an icon when a control is built. Each one is made once and shared.</para>
/// <para>Expected outcome: A texture of 16 by 16 pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ChromeIcons
{
    /// <summary>The side of every icon in pixels.</summary>
    private const int Size = 16;

    /// <summary>The icons made so far, by name.</summary>
    private static readonly Dictionary<string, ImageTexture> Made = [];

    /// <summary>A chevron that points up.</summary>
    /// <remarks>
    /// <para>Purpose: The expand control of the selection panel while it is compact.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white chevron.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture ChevronUp => Of("up", [(3f, 10f, 8f, 5f), (8f, 5f, 13f, 10f)]);

    /// <summary>A chevron that points down.</summary>
    /// <remarks>
    /// <para>Purpose: The expand control while the panel is expanded.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white chevron.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture ChevronDown => Of("down", [(3f, 5f, 8f, 10f), (8f, 10f, 13f, 5f)]);

    /// <summary>A cross.</summary>
    /// <remarks>
    /// <para>Purpose: Close controls and cancel controls.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white cross.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Cross => Of("cross", [(4f, 4f, 12f, 12f), (12f, 4f, 4f, 12f)]);

    /// <summary>A check mark.</summary>
    /// <remarks>
    /// <para>Purpose: A ticked check box or a selected toggle.</para>
    /// <para>When to use: On a check box or a toggle.</para>
    /// <para>Expected outcome: A white tick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Check => Of("check", [(3f, 8.5f, 6.5f, 12f), (6.5f, 12f, 13f, 4.5f)]);

    /// <summary>A target reticle.</summary>
    /// <remarks>
    /// <para>Purpose: The aim button shows a reticle and no text, as the reference's does.</para>
    /// <para>When to use: On the selection panel's aim button.</para>
    /// <para>Expected outcome: A white ring with four ticks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Reticle => Of("reticle", [(8f, 2f, 8f, 5f), (8f, 11f, 8f, 14f), (2f, 8f, 5f, 8f), (11f, 8f, 14f, 8f), (8f, 5.5f, 10.5f, 6.5f), (10.5f, 6.5f, 10.5f, 9.5f), (10.5f, 9.5f, 8f, 10.5f), (8f, 10.5f, 5.5f, 9.5f), (5.5f, 9.5f, 5.5f, 6.5f), (5.5f, 6.5f, 8f, 5.5f)]);

    /// <summary>An arrow that points down.</summary>
    /// <remarks>
    /// <para>Purpose: The air-drop button.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white arrow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture ArrowDown => Of("arrow-down", [(8f, 2f, 8f, 13f), (3.5f, 8.5f, 8f, 13f), (12.5f, 8.5f, 8f, 13f)]);

    /// <summary>The icon of a console tab.</summary>
    /// <remarks>
    /// <para>Purpose: A white line drawing above the tab's label.</para>
    /// <para>When to use: On a rail button.</para>
    /// <para>Expected outcome: A texture of 16 by 16 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public static ImageTexture ForTab(ConsoleTab tab) => tab switch
    {
        ConsoleTab.Orders => Of("tab-orders", [(5f, 4f, 13f, 4f), (5f, 8f, 13f, 8f), (5f, 12f, 13f, 12f), (2.5f, 4f, 3f, 4f), (2.5f, 8f, 3f, 8f), (2.5f, 12f, 3f, 12f)]),
        ConsoleTab.Reports => Of("tab-reports", [(3.5f, 2f, 3.5f, 14f), (3.5f, 14f, 12.5f, 14f), (12.5f, 14f, 12.5f, 2f), (12.5f, 2f, 3.5f, 2f), (6f, 6f, 10f, 6f), (6f, 9f, 10f, 9f)]),
        ConsoleTab.Command => Of("tab-command", [(8f, 2f, 9.8f, 6.2f), (9.8f, 6.2f, 14f, 6.6f), (14f, 6.6f, 10.8f, 9.4f), (10.8f, 9.4f, 11.8f, 13.8f), (11.8f, 13.8f, 8f, 11.6f), (8f, 11.6f, 4.2f, 13.8f), (4.2f, 13.8f, 5.2f, 9.4f), (5.2f, 9.4f, 2f, 6.6f), (2f, 6.6f, 6.2f, 6.2f), (6.2f, 6.2f, 8f, 2f)]),
        ConsoleTab.Build => Of("tab-build", [(2f, 13f, 14f, 13f), (3.5f, 13f, 3.5f, 7f), (3.5f, 7f, 8f, 3f), (8f, 3f, 12.5f, 7f), (12.5f, 7f, 12.5f, 13f)]),
        ConsoleTab.Players => Of("tab-players", [(8f, 3f, 8f, 3.5f), (5.5f, 5.5f, 8f, 3f), (8f, 3f, 10.5f, 5.5f), (10.5f, 5.5f, 8f, 8f), (8f, 8f, 5.5f, 5.5f), (3f, 14f, 4f, 10.5f), (4f, 10.5f, 12f, 10.5f), (12f, 10.5f, 13f, 14f)]),
        _ => Of("tab-forces", [(8f, 2f, 13f, 4f), (13f, 4f, 12f, 10f), (12f, 10f, 8f, 14f), (8f, 14f, 4f, 10f), (4f, 10f, 3f, 4f), (3f, 4f, 8f, 2f)]),
    };

    /// <summary>The picture of an unticked check box.</summary>
    /// <remarks>
    /// <para>Purpose: A light teal rounded square with a teal border, the reference's field look.</para>
    /// <para>When to use: As the unchecked icon of the theme's check box.</para>
    /// <para>Expected outcome: A texture of 22 by 22 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture CheckBoxOff => BoxOf(false);

    /// <summary>The picture of a ticked check box.</summary>
    /// <remarks>
    /// <para>Purpose: A light teal rounded square with a dark tick, so the checked state shows at a glance.</para>
    /// <para>When to use: As the checked icon of the theme's check box.</para>
    /// <para>Expected outcome: A texture of 22 by 22 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture CheckBoxOn => BoxOf(true);

    /// <summary>Draws a check box with a border, and a tick when it is on.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the distance to a rounded square for a smooth border, and the tick's segments for the mark.</para>
    /// <para>When to use: By <see cref="CheckBoxOff"/> and <see cref="CheckBoxOn"/>.</para>
    /// <para>Expected outcome: The same texture for the same state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether the box is ticked.</param>
    private static ImageTexture BoxOf(bool on)
    {
        string name = on ? "box-on" : "box-off";
        if (Made.TryGetValue(name, out ImageTexture? known))
        {
            return known;
        }

        const int side = 22;
        const float half = side / 2f;
        Color border = ChromeTheme.ToColor(ChromeColors.FieldBorder);
        Color fill = ChromeTheme.ToColor(ChromeColors.Field);
        (float, float, float, float)[] tick = [(5f, 11.5f, 9.5f, 16f), (9.5f, 16f, 17f, 6.5f)];
        Image image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                float qx = Math.Abs(x + 0.5f - half) - (half - 5f);
                float qy = Math.Abs(y + 0.5f - half) - (half - 5f);
                float distance = MathF.Sqrt((Math.Max(qx, 0f) * Math.Max(qx, 0f)) + (Math.Max(qy, 0f) * Math.Max(qy, 0f))) + Math.Min(Math.Max(qx, qy), 0f) - 4f;
                float inside = Math.Clamp(0.5f - distance, 0f, 1f);
                Color color = distance < -2f ? fill : border;
                if (on)
                {
                    float mark = Math.Clamp(1.9f - tick.Min(segment => DistanceToSegment(x + 0.5f, y + 0.5f, segment)), 0f, 1f);
                    color = color.Lerp(ChromeTheme.ToColor(ChromeColors.FieldText), mark);
                }

                image.SetPixel(x, y, new Color(color.R, color.G, color.B, inside));
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>The picture of a radio mark in a menu.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in radio marks nearly vanish on the dark menus. This one is a light ring, with a gold dot when chosen.</para>
    /// <para>When to use: As the radio icons of the theme's popup menu.</para>
    /// <para>Expected outcome: A texture of 16 by 16 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chosen">Whether the item is chosen.</param>
    public static ImageTexture Radio(bool chosen)
    {
        string name = chosen ? "radio-on" : "radio-off";
        if (Made.TryGetValue(name, out ImageTexture? known))
        {
            return known;
        }

        const int side = 16;
        Image image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                float distance = MathF.Sqrt(MathF.Pow(x + 0.5f - (side / 2f), 2f) + MathF.Pow(y + 0.5f - (side / 2f), 2f));
                float ring = Math.Clamp(1f - MathF.Abs(distance - 6.5f), 0f, 1f);
                float dot = chosen ? Math.Clamp(3.8f - distance, 0f, 1f) : 0f;
                Color color = dot > ring ? new Color(0.949f, 0.757f, 0.306f, dot) : new Color(0.718f, 0.769f, 0.831f, ring);
                image.SetPixel(x, y, color);
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>Makes an icon, or returns the one made earlier.</summary>
    /// <remarks>
    /// <para>Purpose: Draws each segment as a line with a width of about two pixels and soft edges.</para>
    /// <para>When to use: By the properties above.</para>
    /// <para>Expected outcome: The same texture for the same name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name that identifies the icon.</param>
    /// <param name="segments">The line segments, as start x, start y, end x, end y.</param>
    private static ImageTexture Of(string name, (float X1, float Y1, float X2, float Y2)[] segments)
    {
        if (Made.TryGetValue(name, out ImageTexture? known))
        {
            return known;
        }

        Image image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float nearest = segments.Min(segment => DistanceToSegment(x + 0.5f, y + 0.5f, segment));
                image.SetPixel(x, y, new Color(1f, 1f, 1f, Math.Clamp(1.9f - nearest, 0f, 1f)));
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>Gives the distance from a point to a line segment.</summary>
    /// <remarks>
    /// <para>Purpose: The soft edge of a drawn line comes from this distance.</para>
    /// <para>When to use: By <see cref="Of"/> for each pixel.</para>
    /// <para>Expected outcome: The distance in pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="x">The pixel's x.</param>
    /// <param name="y">The pixel's y.</param>
    /// <param name="segment">The segment.</param>
    private static float DistanceToSegment(float x, float y, (float X1, float Y1, float X2, float Y2) segment)
    {
        float dx = segment.X2 - segment.X1;
        float dy = segment.Y2 - segment.Y1;
        float along = Math.Clamp((((x - segment.X1) * dx) + ((y - segment.Y1) * dy)) / ((dx * dx) + (dy * dy)), 0f, 1f);
        float px = segment.X1 + (along * dx) - x;
        float py = segment.Y1 + (along * dy) - y;
        return MathF.Sqrt((px * px) + (py * py));
    }
}
