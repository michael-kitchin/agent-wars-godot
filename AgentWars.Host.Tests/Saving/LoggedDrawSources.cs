using AgentWars.Core.Randomness;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Random sources whose unseeded draws come from a log.</summary>
/// <remarks>
/// <para>Purpose: A loaded run must draw exactly what the uninterrupted run drew. Every purpose but one has a seed, so the seeded sources repeat it. Agreement limits have no seed, so their numbers are taken from the log of the first run, in order.</para>
/// <para>When to use: As the sources of a run that is loaded from a saved moment, wrapped in the recording sources of its full detail.</para>
/// <para>Expected outcome: Seeded purposes give what <see cref="SeededRandomSources"/> gives. Agreement limits give the logged numbers in order. <see cref="AssertUsedUp"/> proves that none is left.</para>
/// <para>Exceptions: <see cref="InvalidOperationException"/> when the game seed is asked for, which only a new match does, or when the log has no number left.</para>
/// </remarks>
/// <param name="agreementLimits">The numbers that the first run drew for agreement limits from the moment of the load on, in order.</param>
internal sealed class LoggedDrawSources(IEnumerable<double> agreementLimits) : IRandomSources
{
    /// <summary>The seeded sources that serve every other purpose.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the numbers of seeded purposes.</para>
    /// <para>When to use: By <see cref="Open"/>.</para>
    /// <para>Expected outcome: A stateless set of sources.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly SeededRandomSources _seeded = new();

    /// <summary>The numbers that wait.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what is left of the log.</para>
    /// <para>When to use: Taken by the agreement limit sources, and counted by <see cref="AssertUsedUp"/>.</para>
    /// <para>Expected outcome: Shrinks with each draw. Guarded by <see cref="_gate"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Queue<double> _waiting = new(agreementLimits);

    /// <summary>Guards the queue, because sides draw on any thread.</summary>
    /// <remarks>
    /// <para>Purpose: Makes each take atomic.</para>
    /// <para>When to use: Around every use of the queue.</para>
    /// <para>Expected outcome: One taker at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>Opens a stream.</summary>
    /// <remarks>
    /// <para>Purpose: The one way a run gets random numbers.</para>
    /// <para>When to use: By the match and its commanders.</para>
    /// <para>Expected outcome: A logged source for agreement limits, a seeded one for the other purposes.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for the game seed.</para>
    /// </remarks>
    /// <param name="stream">The stream.</param>
    public IRandomSource Open(RandomSequence stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return stream.Purpose switch
        {
            RandomPurpose.GameSeed => throw new InvalidOperationException("A loaded match asked for a game seed, which only a new match may draw."),
            RandomPurpose.AgreementLimits => new LoggedSource(this),
            _ => _seeded.Open(stream),
        };
    }

    /// <summary>Proves that every logged number was drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A number that was not drawn means the loaded run did something else than the first one.</para>
    /// <para>When to use: After the loaded run ended.</para>
    /// <para>Expected outcome: Returns when the log is used up.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when numbers are left.</para>
    /// </remarks>
    public void AssertUsedUp()
    {
        lock (_gate)
        {
            if (_waiting.Count > 0)
            {
                throw new InvalidOperationException($"{_waiting.Count} logged agreement limit draws were never taken.");
            }
        }
    }

    /// <summary>Takes the next logged number.</summary>
    /// <remarks>
    /// <para>Purpose: Serves a draw of an agreement limit stream.</para>
    /// <para>When to use: By <see cref="LoggedSource"/>.</para>
    /// <para>Expected outcome: The oldest number in the log.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the log is empty.</para>
    /// </remarks>
    private double Take()
    {
        lock (_gate)
        {
            return _waiting.TryDequeue(out double value) ? value : throw new InvalidOperationException("The loaded run drew more agreement limits than the log holds.");
        }
    }

    /// <summary>A source that gives logged numbers.</summary>
    /// <remarks>
    /// <para>Purpose: The agreement limit stream of a loaded run.</para>
    /// <para>When to use: Made by <see cref="Open"/>.</para>
    /// <para>Expected outcome: Each draw is the next number of the log.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the log is empty.</para>
    /// </remarks>
    /// <param name="owner">The sources that hold the log.</param>
    private sealed class LoggedSource(LoggedDrawSources owner) : IRandomSource
    {
        /// <inheritdoc />
        public double NextDouble() => owner.Take();
    }
}
