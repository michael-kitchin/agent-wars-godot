namespace AgentWars.Core.Randomness;

/// <summary>Describes one generator that a rule opens.</summary>
/// <remarks>
/// <para>Purpose: Gives a source of random numbers its purpose, seed and starting position, so play and replay open the same streams.</para>
/// <para>When to use: Pass it to <see cref="IRandomSources.Open"/>.</para>
/// <para>Expected outcome: A value that compares by its three parts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Purpose">What the generator decides.</param>
/// <param name="Seed">The seed, or null for the two unseeded purposes.</param>
/// <param name="SkippedDraws">How many numbers are drawn and thrown away before the first one is used.</param>
public sealed record RandomSequence(RandomPurpose Purpose, uint? Seed, int SkippedDraws = 0);
