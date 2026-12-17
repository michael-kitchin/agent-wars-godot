using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Keeps the world size of one badge font pixel up to date with the camera.</summary>
/// <remarks>
/// <para>Purpose: The count badge holds between 13 and 20 screen pixels while the coin grows with the zoom. This works out the label's pixel size from the camera's distance and the viewport's height, and says when it changed, so the labels are written only then.</para>
/// <para>When to use: One for a <see cref="UnitLayer"/>, asked each frame.</para>
/// <para>Expected outcome: <see cref="PixelSize"/> follows the whole-pixel step of the badge.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BadgeSizer
{
    /// <summary>The font size that the badge's label is made with.</summary>
    public const int FontSize = 32;

    /// <summary>The step that the size was last worked out for, which is 0 before the first call.</summary>
    private int _step;

    /// <summary>The viewport's height that the size was last worked out for.</summary>
    private double _height;

    /// <summary>The world size of one font pixel at a distance of 1.</summary>
    /// <remarks>
    /// <para>Purpose: Handed to each stack's labels.</para>
    /// <para>When to use: Read after <see cref="Update"/>, and when a stack is made.</para>
    /// <para>Expected outcome: A small positive number, 13 px worth before the first update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public float PixelSize { get; private set; } = (float)CoinBadgeSize.LabelPixelSize(CoinBadgeSize.ReferencePixels, FontSize, 1080.0);

    /// <summary>Works out the size for the camera and says whether it changed.</summary>
    /// <remarks>
    /// <para>Purpose: Walking the pool for every frame would cost, so a caller walks it only when this answers true.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True when the whole-pixel step or the viewport's height changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public bool Update(double distance, double viewportHeight)
    {
        int step = CoinBadgeSize.Step(CoinBadgeSize.CoinPixels(distance, viewportHeight));
        if (step == _step && viewportHeight == _height)
        {
            return false;
        }

        _step = step;
        _height = viewportHeight;
        PixelSize = (float)CoinBadgeSize.LabelPixelSize(step, FontSize, viewportHeight);
        return true;
    }
}
