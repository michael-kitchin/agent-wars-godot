using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Host.Recording;

/// <summary>The random draws that were made since the last step, in the shape of a random draw log.</summary>
/// <remarks>
/// <para>Purpose: Lets a step of a full-detail match be played again with the same dice.</para>
/// <para>When to use: As the payload of a <c>random_draws</c> event.</para>
/// <para>Expected outcome: JSON of the form <c>{"streams":[...],"draws":[[stream,value],...]}</c>, which <see cref="AgentWars.Core.Randomness.RandomDrawLog.Parse"/> reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Streams">The streams that were opened or drawn from.</param>
/// <param name="Draws">The draws in order, each as the stream's index in <paramref name="Streams"/> and the value.</param>
public sealed record RandomDrawsFacts(
    [property: JsonPropertyName("streams")] ImmutableArray<RandomStreamFacts> Streams,
    [property: JsonPropertyName("draws")] ImmutableArray<double[]> Draws);
