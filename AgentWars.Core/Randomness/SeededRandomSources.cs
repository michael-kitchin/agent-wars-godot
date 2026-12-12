using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>Opens real generators for play.</summary>
/// <remarks>
/// <para>Purpose: Gives each stream the generator the reference would use: the seeded one, started after its skipped draws, or an unseeded one.</para>
/// <para>When to use: In the host. Tests that replay a recording use <see cref="ReplayRandomSources"/>.</para>
/// <para>Expected outcome: A fresh generator for every call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeededRandomSources : IRandomSources
{
    /// <summary>Opens a generator for a stream.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that only <see cref="RandomPurpose.GameSeed"/> and <see cref="RandomPurpose.AgreementLimits"/> are unseeded, then builds the source.</para>
    /// <para>When to use: Once when a rule starts a stream.</para>
    /// <para>Expected outcome: A seeded source that has already drawn the skipped numbers, or an unseeded source.</para>
    /// </remarks>
    /// <param name="stream">The stream to open.</param>
    /// <exception cref="ArgumentException">The seed does not fit the purpose, or the skip count is negative.</exception>
    public IRandomSource Open(RandomSequence stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        GameLog.Debug("Opening a {0} random stream", stream.Purpose);
        bool unseededPurpose = stream.Purpose is RandomPurpose.GameSeed or RandomPurpose.AgreementLimits;
        if (stream.SkippedDraws < 0)
        {
            throw new ArgumentException("The number of skipped draws cannot be negative.", nameof(stream));
        }

        if (unseededPurpose != (stream.Seed is null))
        {
            throw new ArgumentException(
                unseededPurpose
                    ? $"The {stream.Purpose} stream has no seed."
                    : $"The {stream.Purpose} stream needs a seed.",
                nameof(stream));
        }

        if (stream.Seed is not { } seed)
        {
            return new UnseededRandomSource();
        }

        var source = new SeededRandomSource(seed);
        for (int skipped = 0; skipped < stream.SkippedDraws; skipped++)
        {
            source.NextDouble();
        }

        return source;
    }
}
