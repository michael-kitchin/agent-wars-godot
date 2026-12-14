using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The map's scale, in the reference's two boxes.</summary>
/// <remarks>
/// <para>Purpose: Draws kilometers over miles at the bottom center of the map, 12 px from the bottom, as Leaflet's scale control does in the reference: 11 px text in `#333` on white at 80%, a 2 px `#777` border without a top on the first line and with one on the second.</para>
/// <para>When to use: Add one to the match interface and give it the ground distance of a pixel and the map's right edge.</para>
/// <para>Expected outcome: A bar that follows the zoom. It is hidden while the distance is unknown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MapScaleBar : Control
{
    private const float FontSize = 11f;
    private const float LineHeight = 17f;
    private const float Padding = 5f;

    private Func<double>? _metersPerPixel;
    private Func<float>? _rightEdge;
    private ScaleBar _bar;

    /// <summary>Joins the bar to the map.</summary>
    /// <remarks>
    /// <para>Purpose: The bar reads the camera each frame.</para>
    /// <para>When to use: Once, when the match's map has loaded.</para>
    /// <para>Expected outcome: The bar shows the scale.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="metersPerPixel">Gives the ground distance of one pixel at the middle of the view.</param>
    /// <param name="rightEdge">Gives the right edge of the map, where the console starts.</param>
    public void Attach(Func<double> metersPerPixel, Func<float> rightEdge)
    {
        _metersPerPixel = metersPerPixel;
        _rightEdge = rightEdge;
    }

    /// <summary>Starts with the mouse ignored.</summary>
    /// <remarks>
    /// <para>Purpose: The bar must not take clicks from the map.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A control that ignores the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    /// <summary>Updates the lines and puts the bar in place.</summary>
    /// <remarks>
    /// <para>Purpose: Centers the bar on the map, 12 px above the bottom of the window.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: A redraw when a line changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_metersPerPixel is null || _rightEdge is null)
        {
            return;
        }

        ScaleBar next = ScaleBars.Of(_metersPerPixel());
        Visible = next.MetricWidth > 0;
        if (!next.Equals(_bar))
        {
            _bar = next;
            QueueRedraw();
        }

        Font font = GetThemeDefaultFont();
        float width = Math.Max(WidthOf(font, _bar.MetricText, _bar.MetricWidth), WidthOf(font, _bar.ImperialText, _bar.ImperialWidth));
        Size = new Vector2(width, (2f * LineHeight) - 2f);
        Position = new Vector2(((_rightEdge() - width) / 2f), GetParentAreaSize().Y - 12f - Size.Y);
    }

    private static float WidthOf(Font font, string text, int lineWidth) =>
        Math.Max(lineWidth, font.GetStringSize(text, HorizontalAlignment.Left, -1, (int)FontSize).X + (2f * Padding) + 4f);

    /// <summary>Draws the two boxes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's look.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Two lines of text in bordered boxes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Draw()
    {
        Font font = GetThemeDefaultFont();
        var fill = new Color(1f, 1f, 1f, 0.8f);
        var edge = new Color(0.467f, 0.467f, 0.467f);
        var text = new Color(0.2f, 0.2f, 0.2f);
        DrawLine(font, 0f, _bar.MetricText, _bar.MetricWidth, false, fill, edge, text);
        DrawLine(font, LineHeight - 2f, _bar.ImperialText, _bar.ImperialWidth, true, fill, edge, text);
    }

    private void DrawLine(Font font, float top, string label, int width, bool withTop, Color fill, Color edge, Color text)
    {
        float boxWidth = WidthOf(font, label, width);
        DrawRect(new Rect2(0f, top, boxWidth, LineHeight), fill);
        DrawRect(new Rect2(0f, top, 2f, LineHeight), edge);
        DrawRect(new Rect2(boxWidth - 2f, top, 2f, LineHeight), edge);
        DrawRect(new Rect2(0f, top + LineHeight - 2f, boxWidth, 2f), edge);
        if (withTop)
        {
            DrawRect(new Rect2(0f, top, boxWidth, 2f), edge);
        }

        DrawString(font, new Vector2(Padding + 2f, top + 2f + (FontSize * 0.95f)), label, HorizontalAlignment.Left, -1f, (int)FontSize, text);
    }
}
