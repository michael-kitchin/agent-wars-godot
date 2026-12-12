using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>The reference build's mulberry32 generator.</summary>
/// <remarks>
/// <para>Purpose: Gives the same sequence as the reference for the same seed, which the real engine needs for parity. It is not a game rule.</para>
/// <para>When to use: In the host, with the match seed.</para>
/// <para>Expected outcome: A repeatable sequence of numbers in [0, 1).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="seed">The starting state.</param>
public sealed class SeededRandomSource(uint seed) : IRandomSource
{
    /// <summary>The generator's 32-bit state, advanced on each draw.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes every later draw, so the same seed gives the same sequence.</para>
    /// <para>When to use: Changed only by <see cref="NextDouble"/>.</para>
    /// <para>Expected outcome: Starts as the seed and wraps around at 2^32.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private uint _state = seed;

    /// <summary>Draws the next number with the mulberry32 steps.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the reference's arithmetic, using wrapping 32-bit math in place of JavaScript's imul.</para>
    /// <para>When to use: Through <see cref="IRandomSource"/>.</para>
    /// <para>Expected outcome: A value at least 0 and below 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double NextDouble()
    {
        GameLog.Debug("Drawing the next random number");
        unchecked
        {
            _state += 0x6D2B79F5;
            uint t = _state;
            t = (t ^ (t >> 15)) * (t | 1);
            t ^= t + ((t ^ (t >> 7)) * (t | 61));
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
