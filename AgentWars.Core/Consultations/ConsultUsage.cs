using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>The cost and tokens that one consultation used.</summary>
/// <remarks>
/// <para>Purpose: Adds up what every call of a consultation reported.</para>
/// <para>When to use: One for each consultation. Add each completion to it.</para>
/// <para>Expected outcome: Totals that only grow.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultUsage
{
    /// <summary>The cost in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: What the calls cost.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero when no call reported a cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Cost { get; private set; }

    /// <summary>The tokens sent.</summary>
    /// <remarks>
    /// <para>Purpose: What the prompts used.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero when no call reported tokens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int InputTokens { get; private set; }

    /// <summary>The tokens received.</summary>
    /// <remarks>
    /// <para>Purpose: What the replies used.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero when no call reported tokens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int OutputTokens { get; private set; }

    /// <summary>The input tokens that the provider served from its cache.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the prompt cache saved.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero when no call reported them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int CachedTokens { get; private set; }

    /// <summary>The input tokens that were written to the provider's cache.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the prompt cache cost.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero when no call reported them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int CacheWriteTokens { get; private set; }

    /// <summary>Adds what one completion reported.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the totals.</para>
    /// <para>When to use: After each completion that was read.</para>
    /// <para>Expected outcome: Missing figures count as zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="usage">The completion's usage, or null.</param>
    public void Add(ChatUsage? usage)
    {
        if (usage is null)
        {
            return;
        }

        Cost += usage.Cost ?? 0;
        InputTokens += usage.PromptTokens ?? 0;
        OutputTokens += usage.CompletionTokens ?? 0;
        CachedTokens += usage.CachedTokens ?? 0;
        CacheWriteTokens += usage.CacheWriteTokens ?? 0;
    }
}
