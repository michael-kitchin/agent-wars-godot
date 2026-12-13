using System.Text.Json.Nodes;

namespace AgentWars.Core.ModelCalls;

/// <summary>One request for the transport to send.</summary>
/// <remarks>
/// <para>Purpose: Bundles what a send needs.</para>
/// <para>When to use: The client makes one for each send.</para>
/// <para>Expected outcome: An immutable record. The transport never changes the body, it works on a copy.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The seat's key.</param>
/// <param name="Limits">What that key has taught the host.</param>
/// <param name="Body">The request body.</param>
/// <param name="Label">The caller's name for the call.</param>
/// <param name="Observer">Receives the attempts and lines, or null.</param>
public sealed record ChatCall(ApiKey Key, KeyLimits Limits, JsonObject Body, string Label, IModelCallObserver? Observer);
