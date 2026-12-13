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
    Throughput,

    /// <summary>The provider with the lowest price.</summary>
    Price,

    /// <summary>The provider with the lowest latency.</summary>
    Latency,

    /// <summary>The priority service, chosen by a <c>:nitro</c> suffix on the model.</summary>
    Nitro,
}
