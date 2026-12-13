namespace AgentWars.Core.ModelCalls;

/// <summary>How OpenRouter should pick a provider for a model.</summary>
/// <remarks>
/// <para>Purpose: A seat's choice of provider ordering. Its request text is given by <see cref="ProviderRouting"/>.</para>
/// <para>When to use: In <see cref="SeatModel"/>.</para>
/// <para>Expected outcome: Throughput is the default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ProviderSort
{
    /// <summary>The provider with the highest throughput.</summary>
    /// <remarks>
    /// <para>Purpose: Long replies finish soonest, so it is the default.</para>
    /// <para>When to use: When a seat has no choice.</para>
    /// <para>Expected outcome: Sent as <c>throughput</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Throughput,

    /// <summary>The provider with the lowest price.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cost of a match low.</para>
    /// <para>When to use: When a player prefers it.</para>
    /// <para>Expected outcome: Sent as <c>price</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Price,

    /// <summary>The provider with the lowest latency.</summary>
    /// <remarks>
    /// <para>Purpose: The first part of a reply comes soonest.</para>
    /// <para>When to use: When a player prefers it.</para>
    /// <para>Expected outcome: Sent as <c>latency</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Latency,

    /// <summary>The priority service, chosen by a <c>:nitro</c> suffix on the model.</summary>
    /// <remarks>
    /// <para>Purpose: OpenRouter's own shortcut for its fastest service.</para>
    /// <para>When to use: When a player prefers it.</para>
    /// <para>Expected outcome: No <c>provider</c> is sent. A model that already has a suffix is sorted by throughput instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Nitro,
}
