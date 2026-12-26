using System.Collections.Immutable;

namespace AgentWars.Presentation.Messages;

/// <summary>Where the marks and the first line of text of a message line stand.</summary>
/// <remarks>
/// <para>Purpose: An arrow, a flag and a line of text have different heights, and a row that aligns their tops reads as crooked.</para>
/// <para>When to use: By a row that has marks before its text.</para>
/// <para>Expected outcome: Offsets that bring every item's middle to the middle of the tallest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InlineMarks
{
    /// <summary>Gets how far each item moves down.</summary>
    /// <remarks>
    /// <para>Purpose: Centres the items on one another. A text that wraps keeps its first line there, and its later lines go down from it.</para>
    /// <para>When to use: With the heights of the marks and of the text's first line, in row order.</para>
    /// <para>Expected outcome: Half of what each item lacks of the tallest, in whole pixels, never negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heights">The heights.</param>
    /// <returns>One offset for each height.</returns>
    public static ImmutableArray<float> TopOffsets(ImmutableArray<float> heights)
    {
        if (heights.IsDefaultOrEmpty)
        {
            return [];
        }

        float tallest = heights.Max();
        return [.. heights.Select(height => MathF.Round((tallest - height) / 2f, MidpointRounding.AwayFromZero))];
    }
}
