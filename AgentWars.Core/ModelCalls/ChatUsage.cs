namespace AgentWars.Core.ModelCalls;

/// <summary>What a reply cost and how many tokens it used.</summary>
/// <remarks>
/// <para>Purpose: Lets the AI commander add up cost and tokens, cached ones included.</para>
/// <para>When to use: Read from <see cref="ChatCompletion.Usage"/>.</para>
/// <para>Expected outcome: Each value is null when the reply does not give it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cost">The cost in US dollars.</param>
/// <param name="PromptTokens">The tokens sent.</param>
/// <param name="CompletionTokens">The tokens received.</param>
/// <param name="CachedTokens">The prompt tokens that were read from a cache.</param>
/// <param name="CacheWriteTokens">The prompt tokens that were written to a cache.</param>
public sealed record ChatUsage(double? Cost, int? PromptTokens, int? CompletionTokens, int? CachedTokens, int? CacheWriteTokens);
