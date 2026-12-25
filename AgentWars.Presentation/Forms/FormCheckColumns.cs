namespace AgentWars.Presentation.Forms;

/// <summary>Where the two columns of self-labelled check boxes and radio buttons stand.</summary>
/// <remarks>
/// <para>Purpose: Rows of labeled check boxes go in paired columns: each row holds two, and each is left-aligned in its column. The second column lines up with the form's own columns when it can.</para>
/// <para>When to use: The client's form container calls <see cref="Solve"/> once for each layout pass, after the pair columns are solved.</para>
/// <para>Expected outcome: The first column starts at the form's left edge. The second starts at the boundary that the caller names, or after the widest first-column box and the gap if that is farther right, so no box overlaps its neighbor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SecondX">Where the second column starts.</param>
/// <param name="Width">The width that both columns need.</param>
public sealed record FormCheckColumns(float SecondX, float Width)
{
    /// <summary>The least gap between the first column's widest box and the second column.</summary>
    public const float MinimumGap = 24f;

    /// <summary>The narrowest width that a wrapped label is broken to.</summary>
    public const float MinimumWrapWidth = 60f;

    /// <summary>Gives the widths that the labels of the two columns are wrapped to.</summary>
    /// <remarks>
    /// <para>Purpose: A long label wraps inside its column and does not push the second column right or widen the form.</para>
    /// <para>When to use: Before <see cref="Solve"/>, in a form whose boxes wrap.</para>
    /// <para>Expected outcome: The first column's text stops <see cref="MinimumGap"/> before the boundary, and the second's at the pair columns' right edge. Neither is under <see cref="MinimumWrapWidth"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="boundary">Where the second column starts.</param>
    /// <param name="pairsWidth">The width of the form's pair columns.</param>
    /// <param name="boxOverhead">A box's width without its text.</param>
    public static (float First, float Second) WrapWidths(float boundary, float pairsWidth, float boxOverhead) =>
        (Math.Max(MinimumWrapWidth, boundary - MinimumGap - boxOverhead), Math.Max(MinimumWrapWidth, pairsWidth - boundary - boxOverhead));

    /// <summary>Gives the offset that keeps a wrapped box's mark level with its first line.</summary>
    /// <remarks>
    /// <para>Purpose: A check mark is centred in its box's height, so a taller box moves it down by half the added height.</para>
    /// <para>When to use: When a box shows a wrapped label.</para>
    /// <para>Expected outcome: Minus half the height that the added lines take, rounded, and 0 for one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wrappedHeight">The height of the wrapped text.</param>
    /// <param name="lineHeight">The height of the same text on one line.</param>
    public static int BoxOffset(float wrappedHeight, float lineHeight) => -(int)MathF.Round(Math.Max(0f, wrappedHeight - lineHeight) / 2f);

    /// <summary>Places the two columns.</summary>
    /// <remarks>
    /// <para>Purpose: One answer for every row of boxes in a form, so that the columns line up from row to row.</para>
    /// <para>When to use: On every layout pass of a form that holds self-labelled boxes.</para>
    /// <para>Expected outcome: A second column at the boundary or farther right, and a width that holds the widest second box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="boundary">The x of the form's own second column, or of its control column in a form of one pair per row.</param>
    /// <param name="firstWidest">The widest box in the first column.</param>
    /// <param name="secondWidest">The widest box in the second column, or 0 when no row has one.</param>
    public static FormCheckColumns Solve(float boundary, float firstWidest, float secondWidest)
    {
        float second = Math.Max(boundary, firstWidest + (secondWidest > 0f ? MinimumGap : 0f));
        return new FormCheckColumns(second, secondWidest > 0f ? second + secondWidest : firstWidest);
    }
}
