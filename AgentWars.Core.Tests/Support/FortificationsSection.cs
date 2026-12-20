namespace AgentWars.Core.Tests.Support;

/// <summary>The four exported prompts that no longer hold the Fortifications rule, and the way to compare them.</summary>
/// <remarks>
/// <para>Purpose: A commander's prompt now holds the Fortifications rule only when production is on or the commander knows of a fortified hex. In four exported consultations the seat knows of none, so the port's first message lacks the section that Electron's has. The tests take the section out of Electron's text and compare the rest in full.</para>
/// <para>When to use: Wherever a test compares the first message of one of the exported consultations with the port's.</para>
/// <para>Expected outcome: For the four listed consultations the text without the section. For every other consultation the text unchanged.</para>
/// <para>Exceptions: An invalid operation exception when a listed consultation's text does not hold the section exactly once.</para>
/// </remarks>
internal static class FortificationsSection
{
    /// <summary>The heading of the section.</summary>
    /// <remarks>
    /// <para>Purpose: The line that opens the section.</para>
    /// <para>When to use: By <see cref="FromElectron"/>.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Heading = "## Fortifications";

    private static readonly HashSet<string> Labels = new(StringComparer.Ordinal)
    {
        "europe turn 2 opponent2",
        "world turn 4 opponent3",
        "concert turn 2 opponent",
        "player turn 2 opponent2",
    };

    /// <summary>Tells whether the consultation is one of the four.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test count the consultations that it compared without the section.</para>
    /// <para>When to use: With the label "match turn N seat" that the tests use.</para>
    /// <para>Expected outcome: True for the four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label of the consultation.</param>
    public static bool Applies(string label) => Labels.Contains(label);

    /// <summary>Gives Electron's first message as the corrected rule writes it.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: On the system prompt of an exported consultation.</para>
    /// <para>Expected outcome: The text without the section for the four, and the same text for the others.</para>
    /// <para>Exceptions: An invalid operation exception when a listed consultation has no section.</para>
    /// </remarks>
    /// <param name="label">The label of the consultation.</param>
    /// <param name="text">Electron's system prompt.</param>
    public static string FromElectron(string label, string text) => Applies(label) ? CorrectedPrompt.WithoutSection(text, Heading) : text;
}
