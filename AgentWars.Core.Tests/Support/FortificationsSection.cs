using System.Collections.Immutable;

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

/// <summary>Gives Electron's prompt text as the corrected rules write it.</summary>
/// <remarks>
/// <para>Purpose: One entry point for every comparison of an exported prompt message: the Fortifications section is cut where the corrected rule leaves it out, and the fixed phrases that changed on purpose are translated. Everything else is compared as it was.</para>
/// <para>When to use: On every exported message that a test compares with the port's.</para>
/// <para>Expected outcome: The translated text. The label names the consultation as "match turn N seat".</para>
/// <para>Exceptions: An invalid operation exception when a listed consultation has no Fortifications section.</para>
/// </remarks>
internal static class ElectronPrompt
{
    /// <summary>Translates one message of an exported consultation.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: For each message, with the same label for all of a consultation.</para>
    /// <para>Expected outcome: The message without the cut section and with the fixed phrases translated.</para>
    /// <para>Exceptions: See the type.</para>
    /// </remarks>
    /// <param name="label">The label of the consultation.</param>
    /// <param name="position">The position of the message in the first request, or -1 for a later message.</param>
    /// <param name="text">Electron's message.</param>
    /// <param name="portText">The port's message, whose option rows replace Electron's in the listed consultations, or null to leave the rows alone.</param>
    public static string Message(string label, int position, string text, string? portText = null)
    {
        return Rows(label, CorrectedPrompt.Translate(position == 0 ? FortificationsSection.FromElectron(label, text) : text), position == 2 ? portText : null, true);
    }

    /// <summary>Translates a section of an exported consultation.</summary>
    /// <remarks>
    /// <para>Purpose: A section test compares one section of the prompt, which may hold the table whose rows differ in the listed consultations.</para>
    /// <para>When to use: By the tests that compare one section.</para>
    /// <para>Expected outcome: The translated section. In a listed consultation whose section and whose port text both hold the Operation Options table, Electron's rows are replaced by the port's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label of the consultation.</param>
    /// <param name="text">Electron's section.</param>
    /// <param name="portText">The port's section.</param>
    public static string Section(string label, string text, string portText) => Rows(label, CorrectedPrompt.Translate(text), portText, false);

    private static string Rows(string label, string translated, string? portText, bool strict)
    {
        if (portText is null || !OptionRowDifferences.Applies(label) || !translated.Contains(OptionRowDifferences.Heading, StringComparison.Ordinal) || !portText.Contains(OptionRowDifferences.Heading, StringComparison.Ordinal))
        {
            return translated;
        }

        ImmutableArray<string> electron = CorrectedPrompt.SplitTable(translated, OptionRowDifferences.Heading).Rows;
        ImmutableArray<string> port = CorrectedPrompt.SplitTable(portText, OptionRowDifferences.Heading).Rows;
        return strict && electron.SequenceEqual(port, StringComparer.Ordinal)
            ? throw new InvalidOperationException($"{label}: the rows of the Operation Options table no longer differ from Electron's.")
            : CorrectedPrompt.ReplaceRows(translated, OptionRowDifferences.Heading, port);
    }
}
