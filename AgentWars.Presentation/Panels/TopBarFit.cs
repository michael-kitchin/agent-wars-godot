namespace AgentWars.Presentation.Panels;

/// <summary>Fits the side names into the room that the top bar has.</summary>
/// <remarks>
/// <para>Purpose: The reference lets the side names shrink with an ellipsis before anything leaves the bar. With six sides and long names the bar would otherwise push the date, Settings and Help off the right edge.</para>
/// <para>When to use: After the bar is laid out, with the width by which it is too wide.</para>
/// <para>Expected outcome: Name widths that take the overflow away in proportion to each name's own width, none below the minimum.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TopBarFit
{
    /// <summary>The narrowest a name may get, which is room for the ellipsis. The badge beside it still tells the side.</summary>
    public const float MinimumNameWidth = 16f;

    /// <summary>Shrinks the names.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the overflow from the widest names first in proportion, and never goes below <see cref="MinimumNameWidth"/> or above the natural width.</para>
    /// <para>When to use: By the top bar when its content is wider than the window.</para>
    /// <para>Expected outcome: One width for each name, the natural widths when nothing overflows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="natural">The widths of the names as they would be written in full.</param>
    /// <param name="overflow">The width to take away altogether, zero or less for none.</param>
    public static float[] Shrink(IReadOnlyList<float> natural, float overflow)
    {
        ArgumentNullException.ThrowIfNull(natural);
        float[] widths = [.. natural];
        float remaining = overflow;
        for (int round = 0; round < widths.Length && remaining > 0.5f; round++)
        {
            float room = widths.Where(width => width > MinimumNameWidth).Sum(width => width);
            if (room <= 0f)
            {
                break;
            }

            float taken = 0f;
            for (int index = 0; index < widths.Length; index++)
            {
                if (widths[index] <= MinimumNameWidth)
                {
                    continue;
                }

                float cut = Math.Min(remaining * widths[index] / room, widths[index] - MinimumNameWidth);
                widths[index] -= cut;
                taken += cut;
            }

            remaining -= taken;
        }

        return widths;
    }
}
