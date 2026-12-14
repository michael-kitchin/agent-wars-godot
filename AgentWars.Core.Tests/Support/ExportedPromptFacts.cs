using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads facts of a consultation from its exported system prompt.</summary>
/// <remarks>
/// <para>Purpose: A consultation may run with no tools, so the exported groups do not say which tools its prompt lists.</para>
/// <para>When to use: By the tests that rebuild a prompt, an opening message or a schema.</para>
/// <para>Expected outcome: The tool names in the order listed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class ExportedPromptFacts
{
    /// <summary>Lists the tools that an exported prompt names.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tool list that the prompt was written with.</para>
    /// <para>When to use: By the tests that rebuild a prompt.</para>
    /// <para>Expected outcome: The names of the numbered lines under Available Tools.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prompt">The exported system prompt.</param>
    public static ImmutableArray<string> ListedTools(string prompt) =>
        ExportedConsultations.Section(prompt, "# Available Tools") is { } body
            ? [.. ToolLine().Matches(body).Select(match => match.Groups[1].Value)]
            : [];

    /// <summary>Matches a numbered tool line.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the name of a listed tool.</para>
    /// <para>When to use: By <c>ListedTools</c>.</para>
    /// <para>Expected outcome: A pattern whose first group is the name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?m)^\d+\. ([a-z_]+)\(")]
    private static partial Regex ToolLine();
}
