using System.Text.Json.Serialization;

namespace AgentWars.Host.Recording;

/// <summary>One random stream that was opened, in the shape of a random draw log.</summary>
/// <remarks>
/// <para>Purpose: Names a stream's purpose, seed and skipped draws, so that the draws can be played back.</para>
/// <para>When to use: In <see cref="RandomDrawsFacts"/>.</para>
/// <para>Expected outcome: The purpose is in camel case, as <see cref="AgentWars.Core.Randomness.RandomDrawLog.Parse"/> reads it. A null seed is kept as a null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Purpose">The purpose, in camel case.</param>
/// <param name="Seed">The seed, or null for a stream that has none.</param>
/// <param name="SkippedDraws">How many draws the stream skips first.</param>
public sealed record RandomStreamFacts(
    [property: JsonPropertyName("purpose")] string Purpose,
    [property: JsonPropertyName("seed"), JsonIgnore(Condition = JsonIgnoreCondition.Never)] uint? Seed,
    [property: JsonPropertyName("skippedDraws")] int SkippedDraws);
