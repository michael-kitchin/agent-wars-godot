namespace AgentWars.Presentation.Panels;

/// <summary>Where the title screen's column goes, so that it never meets the footer.</summary>
/// <remarks>
/// <para>Purpose: The column's entries grow with Continue and the multiplayer buttons, and a short window would put the last of them under the
/// version line.</para>
/// <para>When to use: By the title screen, on every change of its size or entries.</para>
/// <para>Expected outcome: The column's top, the height and gap of an entry, and whether the entries scroll.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ColumnTop">The column's top, in pixels from the window's top.</param>
/// <param name="EntryHeight">The height of an entry's button.</param>
/// <param name="EntryGap">The gap between entries.</param>
/// <param name="Scrolls">Whether the entries scroll in the room above the footer.</param>
public readonly record struct TitleLayout(float ColumnTop, float EntryHeight, float EntryGap, bool Scrolls)
{
    /// <summary>The column's top in a window with room to spare.</summary>
    public const float Top = 96f;

    /// <summary>The highest the column moves.</summary>
    public const float MinimumTop = 32f;

    /// <summary>The height of an entry.</summary>
    public const float FullEntry = 48f;

    /// <summary>The gap between entries.</summary>
    public const float FullGap = 10f;

    /// <summary>The height of an entry in a short window.</summary>
    public const float CompactEntry = 40f;

    /// <summary>The gap between entries in a short window.</summary>
    public const float CompactGap = 6f;

    /// <summary>How far the footer's top stands above the window's bottom.</summary>
    public const float FooterRise = 44f;

    /// <summary>The least room between the column and the footer.</summary>
    public const float MinimumGap = 16f;

    /// <summary>Gets the layout for a window.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the first of these that leaves the footer clear: the full layout, the same entries with the column moved up, then
    /// compact entries at the highest place, and last compact entries that scroll.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: A column that ends at least <see cref="MinimumGap"/> above the footer, or one that scrolls. A taller window never
    /// gives a lower top.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowHeight">The window's height.</param>
    /// <param name="headHeight">The height of the tagline, the name and the spacer, with the gaps to the first entry.</param>
    /// <param name="entryCount">The number of entries.</param>
    /// <param name="footerHeight">The footer's height.</param>
    /// <returns>The layout.</returns>
    public static TitleLayout For(float windowHeight, float headHeight, int entryCount, float footerHeight)
    {
        float bottom = EntriesEnd(windowHeight, footerHeight);
        float full = bottom - headHeight - Stack(entryCount, FullEntry, FullGap);
        if (full >= MinimumTop)
        {
            return new TitleLayout(Math.Min(full, Top), FullEntry, FullGap, false);
        }

        float compact = bottom - headHeight - Stack(entryCount, CompactEntry, CompactGap);
        return new TitleLayout(MinimumTop, CompactEntry, CompactGap, compact < MinimumTop);
    }

    /// <summary>Gets the lowest that the column may reach.</summary>
    /// <remarks>
    /// <para>Purpose: The scrolled entries end here.</para>
    /// <para>When to use: By <see cref="For"/> and the title screen.</para>
    /// <para>Expected outcome: The footer's top less <see cref="MinimumGap"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowHeight">The window's height.</param>
    /// <param name="footerHeight">The footer's height.</param>
    /// <returns>The height from the window's top.</returns>
    public static float EntriesEnd(float windowHeight, float footerHeight) => windowHeight - Math.Max(FooterRise, footerHeight) - MinimumGap;

    /// <summary>Gets the height of a stack of entries.</summary>
    private static float Stack(int count, float height, float gap) => count <= 0 ? 0f : (count * height) + ((count - 1) * gap);
}
