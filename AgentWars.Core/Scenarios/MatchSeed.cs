using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Scenarios;

/// <summary>Chooses the seed of a new match.</summary>
/// <remarks>
/// <para>Purpose: Uses the requested seed, or draws one from the unseeded game seed stream.</para>
/// <para>When to use: When a match is created, before any doctrine stream is opened.</para>
/// <para>Expected outcome: A 31-bit seed, or the one requested.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchSeed
{
    /// <summary>The number of seeds that a drawn seed can take.</summary>
    /// <remarks>
    /// <para>Purpose: A drawn seed is at most 2147483647, as in the reference.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: 2147483648.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double SeedRange = 2147483648;

    /// <summary>Gives the seed of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the requested seed, or opens the game seed stream, draws once and scales the draw.</para>
    /// <para>When to use: Once when a match is created.</para>
    /// <para>Expected outcome: The seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="requested">The requested seed, or null.</param>
    /// <param name="random">The random sources.</param>
    public static uint Resolve(uint? requested, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Choosing the match seed, requested {0}", requested);
        return requested ?? (uint)Math.Floor(random.Open(new RandomSequence(RandomPurpose.GameSeed, null)).NextDouble() * SeedRange);
    }
}
