using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>A hash of text that never changes.</summary>
/// <remarks>
/// <para>Purpose: Gives the reference's 32-bit FNV-1a hash over UTF-16 code units, which picks where each unit is born.</para>
/// <para>When to use: By the birth origin choice.</para>
/// <para>Expected outcome: The same number on every platform.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StableHash
{
    /// <summary>The start value of the hash.</summary>
    /// <remarks>
    /// <para>Purpose: The FNV offset basis.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 2166136261.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const uint OffsetBasis = 2166136261;

    /// <summary>The factor of each step.</summary>
    /// <remarks>
    /// <para>Purpose: The FNV prime.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: 16777619.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const uint Prime = 16777619;

    /// <summary>Hashes text.</summary>
    /// <remarks>
    /// <para>Purpose: For each UTF-16 code unit, XORs it in and multiplies by the prime, wrapping around.</para>
    /// <para>When to use: By the birth origin choice.</para>
    /// <para>Expected outcome: The hash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to hash.</param>
    public static uint Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        GameLog.Trace("Hashing {0} characters", text.Length);
        uint hash = OffsetBasis;
        foreach (char unit in text)
        {
            hash = unchecked((hash ^ unit) * Prime);
        }

        return hash;
    }
}
