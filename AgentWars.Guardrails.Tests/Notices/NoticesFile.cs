using System.Collections.Immutable;

namespace AgentWars.Guardrails.Tests.Notices;

/// <summary>Splits <c>THIRD-PARTY-NOTICES.md</c> into sections by its <c>##</c> headings.</summary>
/// <remarks>
/// <para>Purpose: A credit has to stand inside the section of its own heading, not anywhere in the file. A license text that holds its own <c>##</c> lines sits in a code fence, and those lines are not headings.</para>
/// <para>When to use: Call <see cref="Parse"/> with the text of the file.</para>
/// <para>Expected outcome: The body of each section, by heading. The first section of a repeated heading wins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class NoticesFile
{
    /// <summary>Reads the sections of a notices text.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the checks a section for each heading.</para>
    /// <para>When to use: Once for each text.</para>
    /// <para>Expected outcome: The heading text without the hashes, and the lines that follow it up to the next <c>##</c> heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The markdown.</param>
    public static ImmutableDictionary<string, string> Parse(string text)
    {
        Dictionary<string, List<string>> sections = new(StringComparer.Ordinal);
        List<string>? current = null;
        bool inFence = false;
        foreach (string line in text.Split('\n').Select(line => line.TrimEnd('\r')))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;
            }

            if (!inFence && line.StartsWith("## ", StringComparison.Ordinal))
            {
                string heading = line[3..].Trim();
                current = sections.ContainsKey(heading) ? null : sections[heading] = [];
            }
            else
            {
                current?.Add(line);
            }
        }

        return sections.ToImmutableDictionary(section => section.Key, section => string.Join('\n', section.Value), StringComparer.Ordinal);
    }
}
