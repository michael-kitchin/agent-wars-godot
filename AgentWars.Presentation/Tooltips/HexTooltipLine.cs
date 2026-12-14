using System.Collections.Immutable;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Builds the lines of a hex tooltip.</summary>
/// <remarks>
/// <para>Purpose: Every section is a bold label and a value, and the sections are set apart by a half-line gap, as in Electron's tooltip.</para>
/// <para>When to use: By the section classes of the hex tooltip.</para>
/// <para>Expected outcome: Immutable runs and lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HexTooltipLine
{
    /// <summary>Makes a line of a bold label and its value.</summary>
    /// <remarks>
    /// <para>Purpose: Electron writes a strong label with a colon, a space and the value.</para>
    /// <para>When to use: For each section.</para>
    /// <para>Expected outcome: Runs for the label and then the value's runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label, without its colon.</param>
    /// <param name="value">The runs of the value.</param>
    public static ImmutableArray<TipRun> Labeled(string label, IEnumerable<TipRun> value) =>
        [new TipRun(label + ":", TipRunStyle.Bold), new TipRun(" "), .. value];

    /// <summary>Makes a line of a bold label and a text value.</summary>
    /// <remarks>
    /// <para>Purpose: Most sections have a plain value.</para>
    /// <para>When to use: For each such section.</para>
    /// <para>Expected outcome: A label run and a value run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label, without its colon.</param>
    /// <param name="value">The value.</param>
    public static ImmutableArray<TipRun> Labeled(string label, string value) => Labeled(label, [new TipRun(value)]);

    /// <summary>Joins runs with a comma and a space.</summary>
    /// <remarks>
    /// <para>Purpose: Electron lists clauses and names on one line this way.</para>
    /// <para>When to use: For lists inside a value.</para>
    /// <para>Expected outcome: The groups' runs with a plain separator between them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The runs of each item.</param>
    public static IEnumerable<TipRun> Joined(IEnumerable<IEnumerable<TipRun>> groups)
    {
        bool first = true;
        foreach (IEnumerable<TipRun> group in groups)
        {
            if (!first)
            {
                yield return new TipRun(", ");
            }

            first = false;
            foreach (TipRun run in group)
            {
                yield return run;
            }
        }
    }

    /// <summary>Stacks sections into a tip with a gap between them.</summary>
    /// <remarks>
    /// <para>Purpose: Electron joins sections with one line break and a half-em spacer.</para>
    /// <para>When to use: To finish a tooltip.</para>
    /// <para>Expected outcome: The sections as lines with a gap line between each pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sections">The lines, in order.</param>
    public static TipText Stack(IReadOnlyList<ImmutableArray<TipRun>> sections)
    {
        ImmutableArray<ImmutableArray<TipRun>>.Builder lines = ImmutableArray.CreateBuilder<ImmutableArray<TipRun>>();
        for (int index = 0; index < sections.Count; index++)
        {
            if (index > 0)
            {
                lines.Add([new TipRun(string.Empty, TipRunStyle.SectionGap)]);
            }

            lines.Add(sections[index]);
        }

        return new TipText(lines.ToImmutable());
    }
}
