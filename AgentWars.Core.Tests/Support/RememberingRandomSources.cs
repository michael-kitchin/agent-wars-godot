using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Support;

/// <summary>Random sources that keep every value they hand out.</summary>
/// <remarks>
/// <para>Purpose: Lets a test compare the draws of a turn with the recorded ones, in order, for each stream.</para>
/// <para>When to use: Around <see cref="SeededRandomSources"/> in the replay tests.</para>
/// <para>Expected outcome: The same values as the wrapped sources, and a copy of them for each opened stream.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RememberingRandomSources(IRandomSources inner) : IRandomSources
{
    /// <summary>The values drawn from each stream, in the order the streams were opened.</summary>
    /// <remarks>
    /// <para>Purpose: What the test compares.</para>
    /// <para>When to use: After the turn.</para>
    /// <para>Expected outcome: One entry for each opened stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<(RandomSequence Stream, List<double> Values)> Streams { get; } = [];

    /// <summary>Opens a stream and remembers what it gives.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the real source.</para>
    /// <para>When to use: By the code under test.</para>
    /// <para>Expected outcome: A source that gives the same values as the wrapped one.</para>
    /// <para>Exceptions: Whatever the wrapped sources throw.</para>
    /// </remarks>
    /// <param name="stream">The stream to open.</param>
    public IRandomSource Open(RandomSequence stream)
    {
        List<double> values = [];
        Streams.Add((stream, values));
        return new Remembering(inner.Open(stream), values);
    }

    /// <summary>Gives the values of the streams opened for a purpose, joined in order.</summary>
    /// <remarks>
    /// <para>Purpose: A turn opens its combat stream once.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The values in the order they were drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="purpose">The purpose.</param>
    public List<double> Drawn(RandomPurpose purpose) => [.. Streams.Where(row => row.Stream.Purpose == purpose).SelectMany(row => row.Values)];

    /// <summary>A source that copies each value it hands out.</summary>
    /// <remarks>
    /// <para>Purpose: The wrapper of one stream.</para>
    /// <para>When to use: Inside <see cref="Open"/>.</para>
    /// <para>Expected outcome: The wrapped values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The real source.</param>
    /// <param name="values">Where the values go.</param>
    private sealed class Remembering(IRandomSource source, List<double> values) : IRandomSource
    {
        /// <summary>Draws the next value and keeps it.</summary>
        /// <remarks>
        /// <para>Purpose: Records each draw.</para>
        /// <para>When to use: By the code under test.</para>
        /// <para>Expected outcome: The wrapped source's next value.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public double NextDouble()
        {
            double value = source.NextDouble();
            values.Add(value);
            return value;
        }
    }
}
