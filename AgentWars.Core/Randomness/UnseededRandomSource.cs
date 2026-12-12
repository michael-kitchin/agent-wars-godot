using System.Security.Cryptography;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>A source of random numbers that nobody can predict.</summary>
/// <remarks>
/// <para>Purpose: Serves the two purposes that the reference leaves unseeded, using the cryptographic generator and never <c>Random.Shared</c>.</para>
/// <para>When to use: Through <see cref="SeededRandomSources"/>, for a null seed.</para>
/// <para>Expected outcome: Numbers in [0, 1) with 53 random bits each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnseededRandomSource : IRandomSource
{
    /// <summary>Draws the next number.</summary>
    /// <remarks>
    /// <para>Purpose: Takes 53 random bits and scales them to a double.</para>
    /// <para>When to use: Whenever a rule needs an unseeded draw.</para>
    /// <para>Expected outcome: A number from 0 up to but not including 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double NextDouble()
    {
        GameLog.Debug("Drawing the next unseeded random number");
        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        RandomNumberGenerator.Fill(bytes);
        return (BitConverter.ToUInt64(bytes) >> 11) * (1.0 / (1UL << 53));
    }
}
