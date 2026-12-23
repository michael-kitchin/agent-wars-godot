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

    /// <summary>An arrow that turns back.</summary>
    /// <remarks>
    /// <para>Purpose: The folded Ready button shows it for Un-ready.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white hooked arrow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Undo => Of("undo", "<path d=\"M5.5 3L2.5 6l3 3M2.5 6H10a3.5 3.5 0 0 1 0 7H6\"/>");

    /// <summary>A chevron that points up.</summary>
    /// <remarks>
    /// <para>Purpose: The expand control of the selection panel while it is compact.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white chevron.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture ChevronUp => Of("up", "<path d=\"M3.5 10l4.5-4.5 4.5 4.5\"/>");

    /// <summary>A chevron that points down.</summary>
    /// <remarks>
    /// <para>Purpose: The expand control while the panel is expanded.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white chevron.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture ChevronDown => Of("down", "<path d=\"M3.5 6l4.5 4.5 4.5-4.5\"/>");

    /// <summary>A cross.</summary>
    /// <remarks>
    /// <para>Purpose: Close controls and cancel controls.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white cross.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Cross => Of("cross", "<path d=\"M4.5 4.5l7 7M11.5 4.5l-7 7\"/>");

    /// <summary>A pencil.</summary>
    /// <remarks>
    /// <para>Purpose: The Edit control of a staged chat line.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white pencil.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Pencil => Of("pencil", "<path d=\"M2.5 13.5l.8-3.2 7.4-7.4 2.4 2.4-7.4 7.4z\"/><path d=\"M9.2 4.4l2.4 2.4\"/>");

    /// <summary>An arrow that points right.</summary>
    /// <remarks>
    /// <para>Purpose: The send control of the chat panel.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white arrow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Send => Of("send", "<path d=\"M2.5 8h10.5M8.5 3.5L13 8l-4.5 4.5\"/>");

    /// <summary>A check mark.</summary>
    /// <remarks>
    /// <para>Purpose: A ticked check box or a selected toggle.</para>
    /// <para>When to use: On a check box or a toggle.</para>
    /// <para>Expected outcome: A white tick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Check => Of("check", "<path d=\"M3 8.5l3.2 3.2L13 4.8\"/>");

    /// <summary>A magnifying glass.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tactical entry button shows a magnifying glass on a contested hex.</para>
    /// <para>When to use: On the battle markers of the map.</para>
    /// <para>Expected outcome: A white ring with a handle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Magnifier => Of("magnifier", "<circle cx=\"6.8\" cy=\"6.8\" r=\"4.3\"/><path d=\"M10 10l4 4\"/>");

    /// <summary>A target reticle.</summary>
    /// <remarks>
    /// <para>Purpose: The aim button shows a reticle and no text, as the reference's does.</para>
    /// <para>When to use: On the selection panel's aim button.</para>
    /// <para>Expected outcome: A white ring with four ticks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Reticle => Of("reticle", "<circle cx=\"8\" cy=\"8\" r=\"4.5\"/><path d=\"M8 1.5v3M8 11.5v3M1.5 8h3M11.5 8h3\"/>");

    /// <summary>A parachute.</summary>
    /// <remarks>
    /// <para>Purpose: The air-drop button.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white parachute, the reference's own path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture AirDrop => Of("air-drop", "<path d=\"M2 7a6 6 0 0 1 12 0\"/><path d=\"M8 7v4M5 11h6\"/>");

    /// <summary>The person's outline that stands before a human seat's name on a top bar chip.</summary>
    /// <remarks>
    /// <para>Purpose: Board 07 marks a person's seat with a one-person outline, drawn from the Players tab's path.</para>
    /// <para>When to use: On a top bar chip of a seat that a person plays.</para>
    /// <para>Expected outcome: A white drawing, 12 pixels square.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture SeatHuman => Of("seat-human", "<circle cx=\"8\" cy=\"5.5\" r=\"2.5\"/><path d=\"M3 14c0-3 2-4.5 5-4.5s5 1.5 5 4.5\"/>", 12);

    /// <summary>The chip glyph that stands before an AI seat's name on a top bar chip.</summary>
    /// <remarks>
    /// <para>Purpose: Board 07 marks an AI seat with a chip glyph, drawn from the Command tab's path.</para>
    /// <para>When to use: On a top bar chip of a seat that an AI commander or a stand-in plays.</para>
    /// <para>Expected outcome: A white drawing, 12 pixels square.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture SeatAi => Of("seat-ai", "<rect x=\"4\" y=\"4\" width=\"8\" height=\"8\" rx=\"1\"/><path d=\"M6 1.5V4M10 1.5V4M6 12v2.5M10 12v2.5M1.5 6H4M1.5 10H4M12 6h2.5M12 10h2.5\"/>", 12);

    /// <summary>The icon of a console tab.</summary>
    /// <remarks>
    /// <para>Purpose: A white line drawing above the tab's label, from the reference's own icon paths. The Players tab has none in the reference, so a person-shaped one is drawn in the same style.</para>
    /// <para>When to use: On a rail button.</para>
    /// <para>Expected outcome: A texture of 16 by 16 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public static ImageTexture ForTab(ConsoleTab tab) => tab switch
    {
        ConsoleTab.Orders => Of("tab-orders", "<path d=\"M5 4h9M5 8h9M5 12h9M2 4h.1M2 8h.1M2 12h.1\"/>", 18),
        ConsoleTab.Reports => Of("tab-reports", "<path d=\"M1.5 9.5l2-6h9l2 6v4h-13zM1.5 9.5h4l1 1.5h3l1-1.5h4\"/>", 18),
        ConsoleTab.Command => Of("tab-command", "<rect x=\"4\" y=\"4\" width=\"8\" height=\"8\" rx=\"1\"/><path d=\"M6 1.5V4M10 1.5V4M6 12v2.5M10 12v2.5M1.5 6H4M1.5 10H4M12 6h2.5M12 10h2.5\"/>", 18),
        ConsoleTab.Build => Of("tab-build", "<path d=\"M1.5 14V7l4 2.2V7l4 2.2V3.5h4.5V14z\"/>", 18),
        ConsoleTab.Players => Of("tab-players", "<circle cx=\"8\" cy=\"5.5\" r=\"2.5\"/><path d=\"M3 14c0-3 2-4.5 5-4.5s5 1.5 5 4.5\"/>", 18),
        _ => Of("tab-forces", "<path d=\"M8 1.8l5.2 2v4.1c0 3-2.2 5.3-5.2 6.3-3-1-5.2-3.3-5.2-6.3V3.8z\"/>", 18),
    };

    /// <summary>The icon of a minimap tab.</summary>
    /// <remarks>
    /// <para>Purpose: A white line drawing above the tab's label, from the reference's own icon paths.</para>
    /// <para>When to use: On a tab of the minimap's row.</para>
    /// <para>Expected outcome: A texture of 18 by 18 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public static ImageTexture ForMapMode(MinimapTab tab) => tab switch
    {
        MinimapTab.Weather => Of("mode-weather", "<path d=\"M4.5 12.5h7a2.6 2.6 0 0 0 .3-5.2 4 4 0 0 0-7.6.9 2.2 2.2 0 0 0 .3 4.3z\"/>", 18),
        MinimapTab.Tech => Of("mode-tech", "<path d=\"M5 5h6v6H5zM7 2.5V5M9 2.5V5M7 11v2.5M9 11v2.5M2.5 7H5M2.5 9H5M11 7h2.5M11 9h2.5\"/>", 18),
        MinimapTab.Control => Of("mode-control", "<path d=\"M4 14V2.5M4 3h7.5L9.7 5.8l1.8 2.7H4\"/>", 18),
        MinimapTab.Production => Of("mode-production", "<path d=\"M8 2v12M10.8 4.6c-.5-.8-1.5-1.3-2.8-1.3-1.6 0-2.8.8-2.8 2.1 0 2.9 5.8 1.6 5.8 4.6 0 1.3-1.2 2.2-3 2.2-1.4 0-2.5-.6-3-1.5\"/>", 18),
        _ => Of("mode-legend", "<path d=\"M2.5 4h2M2.5 8h2M2.5 12h2M6.5 4h7M6.5 8h7M6.5 12h7\"/>", 18),
    };

    /// <summary>A plus.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's Add another opponent button, its own path.</para>
    /// <para>When to use: On a button.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Plus => Of("plus", "<path d=\"M8 3v10M3 8h10\"/>");

    /// <summary>A floppy disk.</summary>
    /// <remarks>
    /// <para>Purpose: A game menu entry's icon, with the path of the reference's menu.</para>
    /// <para>When to use: On a game menu entry.</para>
    /// <para>Expected outcome: A white drawing in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Save => Of("save", "<path d=\"M2.5 2.5h8l3 3v8h-11zM5 2.5v3.5h5V2.5M5 13.5V9.5h6v4\"/>");

    /// <summary>An open folder.</summary>
    /// <remarks>
    /// <para>Purpose: A game menu entry's icon, with the path of the reference's menu.</para>
    /// <para>When to use: On a game menu entry.</para>
    /// <para>Expected outcome: A white drawing in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Load => Of("load", "<path d=\"M1.5 4.5h4.5l1.5 1.5h7v7.5h-13z\"/>");

    /// <summary>An open book.</summary>
    /// <remarks>
    /// <para>Purpose: A game menu entry's icon, with the path of the reference's menu.</para>
    /// <para>When to use: On a game menu entry.</para>
    /// <para>Expected outcome: A white drawing in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Guide => Of("guide", "<path d=\"M2.5 3h4.5a1.5 1.5 0 0 1 1.5 1.5V14a1.5 1.5 0 0 0-1.5-1.5H2.5zM13.5 3H9a1.5 1.5 0 0 0-1.5 1.5M13.5 3v9.5H9a1.5 1.5 0 0 0-1.5 1.5\"/>");

    /// <summary>A power symbol.</summary>
    /// <remarks>
    /// <para>Purpose: A game menu entry's icon, with the path of the reference's menu.</para>
    /// <para>When to use: On a game menu entry.</para>
    /// <para>Expected outcome: A white drawing in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Power => Of("power", "<path d=\"M8 1.8v6M4.4 4.3a5 5 0 1 0 7.2 0\"/>");

    /// <summary>The icon of the top bar's menu button.</summary>
    /// <remarks>
    /// <para>Purpose: Three bars, the reference's own path.</para>
    /// <para>When to use: On the bar's first cell.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Menu => Of("menu", "<path d=\"M2 4h12M2 8h12M2 12h12\"/>");

    /// <summary>The icon of the Settings button.</summary>
    /// <remarks>
    /// <para>Purpose: Three sliders, the reference's own path.</para>
    /// <para>When to use: On the top bar.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Settings => Of("settings", "<path d=\"M2 4h6.5M12.5 4H14M2 8h1.5M7.5 8H14M2 12h8.5\"/><circle cx=\"10.5\" cy=\"4\" r=\"1.8\"/><circle cx=\"5.5\" cy=\"8\" r=\"1.8\"/><circle cx=\"12.3\" cy=\"12\" r=\"1.8\"/>");

    /// <summary>The icon of the Exit Battle button.</summary>
    /// <remarks>
    /// <para>Purpose: A door with an arrow, the reference's own path.</para>
    /// <para>When to use: On the battle header.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Exit => Of("exit", "<path d=\"M6 3H3v10h3M10 5l3 3-3 3M13 8H6\"/>");

    /// <summary>The icon of the Help button.</summary>
    /// <remarks>
    /// <para>Purpose: A question mark in a ring, the reference's own path.</para>
    /// <para>When to use: On the top bar.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Help => Of("help", "<circle cx=\"8\" cy=\"8\" r=\"6.3\"/><path d=\"M6.3 6.2a1.8 1.8 0 1 1 2.5 1.7c-.5.2-.8.6-.8 1.1v.5M8 11.4v.1\"/>");

    /// <summary>The eye before "Observing".</summary>
    /// <remarks>
    /// <para>Purpose: Marks an observer's bar, the reference's own path.</para>
    /// <para>When to use: On the top bar while observing.</para>
    /// <para>Expected outcome: A white drawing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Eye => Of("eye", "<path d=\"M1.5 8s2.5-4.5 6.5-4.5S14.5 8 14.5 8 12 12.5 8 12.5 1.5 8 1.5 8z\" stroke-width=\"1.4\"/><circle cx=\"8\" cy=\"8\" r=\"1.6\" fill=\"#fff\" stroke=\"none\"/>");

    /// <summary>A magnifier.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Follow => Of("follow", "<circle cx=\"6.8\" cy=\"6.8\" r=\"4.3\"/><path d=\"M10 10l4 4\"/>");

    /// <summary>Two triangles that point left.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Rewind => Of("rewind", "<path d=\"M8 3L2 8l6 5zM14 3L8 8l6 5z\"/>");

    /// <summary>A triangle that points left, with a bar.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture StepBack => Of("step-back", "<path d=\"M4 3v10M13 3L6 8l7 5z\"/>");

    /// <summary>A triangle that points right, with a bar.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture StepForward => Of("step-forward", "<path d=\"M12 3v10M3 3l7 5-7 5z\"/>");

    /// <summary>A triangle that points right.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Play => Of("play", "<path d=\"M4 3l9 5-9 5z\"/>");

    /// <summary>Two bars.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Pause => Of("pause", "<path d=\"M4 3h3v10H4zM9 3h3v10H9z\"/>");

    /// <summary>Two triangles that point right.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture FastForward => Of("fast-forward", "<path d=\"M2 3l6 5-6 5zM8 3l6 5-6 5z\"/>");

    /// <summary>Six dots.</summary>
    /// <remarks>
    /// <para>Purpose: A glyph of the replay panel, with the path of the reference's panel.</para>
    /// <para>When to use: On a replay panel button.</para>
    /// <para>Expected outcome: A white outline in the 16 by 16 box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture Grip => Of("grip", "<path d=\"M5 5h.01M11 5h.01M5 8h.01M11 8h.01M5 11h.01M11 11h.01\"/>");

    /// <summary>The picture of an unticked check box.</summary>
    /// <remarks>
    /// <para>Purpose: A light teal rounded square with a teal border, the reference's field look.</para>
    /// <para>When to use: As the unchecked icon of the theme's check box.</para>
    /// <para>Expected outcome: A texture of 14 by 14 pixels, the reference's 0.85 rem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImageTexture CheckBoxOff => BoxOf(false);

    /// <summary>The picture of a ticked check box.</summary>
    /// <remarks>
    /// <para>Purpose: A light teal rounded square with a dark tick, so the checked state shows at a glance.</para>
    /// <para>When to use: As the checked icon of the theme's check box.</para>
    /// <para>Expected outcome: A texture of 14 by 14 pixels, the reference's 0.85 rem.</para>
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

        const int side = 14;
        const float half = side / 2f;
        Color border = ChromeTheme.ToColor(ChromeColors.FieldBorder);
        Color fill = ChromeTheme.ToColor(ChromeColors.Field);
        (float, float, float, float)[] tick = [(3f, 7.4f, 6f, 10.5f), (6f, 10.5f, 11f, 4f)];
        Image image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                float qx = Math.Abs(x + 0.5f - half) - (half - 2f);
                float qy = Math.Abs(y + 0.5f - half) - (half - 2f);
                float distance = MathF.Sqrt((Math.Max(qx, 0f) * Math.Max(qx, 0f)) + (Math.Max(qy, 0f) * Math.Max(qy, 0f))) + Math.Min(Math.Max(qx, qy), 0f) - 2f;
                float inside = Math.Clamp(0.5f - distance, 0f, 1f);
                Color color = distance < -1f ? fill : border;
                if (on)
                {
                    float mark = Math.Clamp(1.3f - tick.Min(segment => DistanceToSegment(x + 0.5f, y + 0.5f, segment)), 0f, 1f);
                    color = color.Lerp(ChromeTheme.ToColor(ChromeColors.FieldText), mark);
                }

                image.SetPixel(x, y, new Color(color.R, color.G, color.B, inside));
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>The picture of a radio mark in a menu or a list.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in radio marks nearly vanish on the dark menus and panels. This one is a light ring, with a gold dot when chosen.</para>
    /// <para>When to use: As the radio icons of the theme's popup menu and of check boxes in a group.</para>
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
                Color color = dot > ring ? ChromeTheme.ToColor(ChromeColors.Selection) with { A = dot } : ChromeTheme.ToColor(ChromeColors.MutedText) with { A = ring };
                image.SetPixel(x, y, color);
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>The round thumb of a slider.</summary>
    /// <remarks>
    /// <para>Purpose: The replay slider's thumb, in the accent color of the reference's style sheet.</para>
    /// <para>When to use: In the theme of a slider.</para>
    /// <para>Expected outcome: A filled circle with a soft edge, 16 by 16 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lit">Whether the thumb is brighter, for hover and drag.</param>
    public static ImageTexture Grabber(bool lit)
    {
        string name = lit ? "grabber-lit" : "grabber";
        if (Made.TryGetValue(name, out ImageTexture? known))
        {
            return known;
        }

        const int side = 16;
        Color color = ChromeTheme.ToColor(ChromeColors.Accent);
        color = lit ? color.Lerp(Colors.White, 0.35f) : color;
        Image image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (int y = 0; y < side; y++)
        {
            for (int x = 0; x < side; x++)
            {
                float distance = MathF.Sqrt(MathF.Pow(x + 0.5f - (side / 2f), 2f) + MathF.Pow(y + 0.5f - (side / 2f), 2f));
                image.SetPixel(x, y, color with { A = Math.Clamp(7.5f - distance, 0f, 1f) });
            }
        }

        var texture = ImageTexture.CreateFromImage(image);
        Made[name] = texture;
        return texture;
    }

    /// <summary>Makes an icon, or returns the one made earlier.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the reference's own icon paths with its line style: 1.5 wide, round caps and joins, in a 16 by 16 view box.</para>
    /// <para>When to use: By the properties above.</para>
    /// <para>Expected outcome: The same texture for the same name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name that identifies the icon.</param>
    /// <param name="body">The SVG elements of the icon.</param>
    /// <param name="px">The side of the texture in pixels.</param>
    private static ImageTexture Of(string name, string body, int px = Size)
    {
        if (Made.TryGetValue(name, out ImageTexture? known))
        {
            return known;
        }

        string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 16 16\" width=\"{px}\" height=\"{px}\" fill=\"none\" stroke=\"#ffffff\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\">{body}</svg>";
        var image = new Image();
        image.LoadSvgFromString(svg);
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
