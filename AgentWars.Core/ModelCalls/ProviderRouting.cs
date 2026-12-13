using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Puts a provider choice into a chat body.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openRouterProviderRouting.ts</c> and the provider names of <c>openRouterProviderSort.ts</c>.</para>
/// <para>When to use: When building a chat body.</para>
/// <para>Expected outcome: Throughput, price and latency send <c>provider.sort</c>. Nitro adds <c>:nitro</c> to the model and sends no <c>provider</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProviderRouting
{
    /// <summary>Gives the frozen request name of a choice.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a choice to the text that the API and the stored file use.</para>
    /// <para>When to use: When writing a body.</para>
    /// <para>Expected outcome: <c>throughput</c>, <c>price</c>, <c>latency</c> or <c>nitro</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a choice.</exception>
    /// <param name="sort">The choice.</param>
    public static string NameOf(ProviderSort sort)
    {
        GameLog.Trace("Naming provider sort {0}", sort);
        return sort switch
        {
            ProviderSort.Throughput => "throughput",
            ProviderSort.Price => "price",
            ProviderSort.Latency => "latency",
            ProviderSort.Nitro => "nitro",
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Not a provider sort."),
        };
    }

    /// <summary>Reads a choice from text, with throughput for anything unknown.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>providerSortOrDefault</c>.</para>
    /// <para>When to use: When reading a stored choice.</para>
    /// <para>Expected outcome: The choice, or <see cref="ProviderSort.Throughput"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static ProviderSort Parse(string? text)
    {
        GameLog.Trace("Parsing provider sort {0}", text);
        return Enum.GetValues<ProviderSort>().FirstOrDefault(s => string.Equals(NameOf(s), text, StringComparison.Ordinal));
    }

    /// <summary>Sets the provider fields of a body.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the given body, which belongs to the caller. Nitro needs a model ID that is not empty and has no colon, otherwise the call sorts by throughput.</para>
    /// <para>When to use: Once, when a body is built.</para>
    /// <para>Expected outcome: <c>provider</c> is never <c>nitro</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The body to change.</param>
    /// <param name="sort">The choice.</param>
    public static void Apply(JsonObject body, ProviderSort sort)
    {
        GameLog.Debug("Applying provider sort {0}", sort);
        if (sort != ProviderSort.Nitro)
        {
            body["provider"] = new JsonObject { ["sort"] = NameOf(sort) };
            return;
        }

        string? modelId = body["model"] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        if (!string.IsNullOrEmpty(modelId) && !modelId.Contains(':', StringComparison.Ordinal))
        {
            body["model"] = modelId + ":nitro";
            body.Remove("provider");
            return;
        }

        GameLog.Info("Provider routing: the model id {0} already has a suffix or is missing, so the call sorts by throughput instead of nitro", modelId);
        body["provider"] = new JsonObject { ["sort"] = NameOf(ProviderSort.Throughput) };
    }
}
