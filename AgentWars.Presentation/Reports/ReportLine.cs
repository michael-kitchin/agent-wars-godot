using System.Collections.Immutable;

namespace AgentWars.Presentation.Reports;

/// <summary>One line of a report.</summary>
/// <remarks>
/// <para>Purpose: A sequence of runs that read as one sentence.</para>
/// <para>When to use: In <see cref="ReportSection"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Runs">The runs in order.</param>
public sealed record ReportLine(ImmutableArray<ReportRun> Runs)
{
    /// <summary>Makes a line of one plain run.</summary>
    /// <remarks>
    /// <para>Purpose: Most update lines are one sentence.</para>
    /// <para>When to use: For a line with no unit, group or hex run.</para>
    /// <para>Expected outcome: A line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The sentence.</param>
    public static ReportLine Of(string text) => new([ReportRun.Plain(text)]);

    /// <summary>The line as plain text.</summary>
    /// <remarks>
    /// <para>Purpose: Tests, tips and logs read a line without its marks.</para>
    /// <para>When to use: When the kinds of the runs do not matter.</para>
    /// <para>Expected outcome: The runs joined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Text => string.Concat(Runs.Select(run => run.Text));
}
