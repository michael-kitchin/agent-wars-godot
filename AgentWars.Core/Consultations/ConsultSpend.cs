using System.Collections.Immutable;

namespace AgentWars.Core.Consultations;

/// <summary>What a model run used.</summary>
/// <remarks>
/// <para>Purpose: Keeps the counts of a run: calls, tokens, cost, tools and the orders it ended with.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: Numbers only. No text of the model's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ConsultSpend
{
    /// <summary>The calls that were sent.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the calls that were sent.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Calls { get; init; }

    /// <summary>The attempts the client made, which is at least the calls.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the attempts the client made, which is at least the calls.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Attempts { get; init; }

    /// <summary>The prompt tokens.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the prompt tokens.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TokensIn { get; init; }

    /// <summary>The completion tokens.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the completion tokens.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TokensOut { get; init; }

    /// <summary>The cached tokens.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cached tokens.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TokensCached { get; init; }

    /// <summary>The cost in US dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the cost in US dollars.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Cost { get; init; }

    /// <summary>How often each tool group was used.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how often each tool group was used.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableDictionary<string, int> ToolCounts { get; init; }

    /// <summary>How many orders of each kind the run ended with.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many orders of each kind the run ended with.</para>
    /// <para>When to use: Set it when a <see cref="ConsultSpend"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableDictionary<string, int> OrdersByKind { get; init; }
}
