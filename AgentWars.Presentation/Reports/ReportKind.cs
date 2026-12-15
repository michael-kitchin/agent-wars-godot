namespace AgentWars.Presentation.Reports;

/// <summary>What filed a report.</summary>
/// <remarks>
/// <para>Purpose: Names the kinds of the Reports tab and their labels.</para>
/// <para>When to use: In <see cref="ReportEntry"/>.</para>
/// <para>Expected outcome: Three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReportKind
{
    /// <summary>A turn summary.</summary>
    Turn,

    /// <summary>A commander's message.</summary>
    Message,

    /// <summary>Any other informational toast, such as a knockout.</summary>
    Notice,
}
