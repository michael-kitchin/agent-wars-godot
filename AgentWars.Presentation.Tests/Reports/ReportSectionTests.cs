using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Tests of how a toast writes a section's title.</summary>
/// <remarks>
/// <para>Purpose: The reference ends every toast title with one colon.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A colon is added once, and a title that has one keeps it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReportSectionTests
{
    /// <summary>A title gets one colon at its end.</summary>
    [Fact]
    public void AToastTitleEndsWithOneColon()
    {
        Assert.Equal("Your Losses:", new ReportSection("Your Losses", null, []).ToastTitle);
        Assert.Equal("Updates:", new ReportSection("Updates:", null, []).ToastTitle);
    }
}
