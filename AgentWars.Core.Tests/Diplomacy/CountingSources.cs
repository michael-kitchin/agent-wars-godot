using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Random sources that count what is drawn.</summary>
/// <remarks>
/// <para>Purpose: Lets a test check that the limits draw exactly once, and that a match with no limits draws nothing.</para>
/// <para>When to use: Pass one to the recording of a reply.</para>
/// <para>Expected outcome: A fixed value for every draw, a count of draws, and the streams that were opened.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CountingSources(double value) : IRandomSources
{
    /// <summary>The value every draw answers.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test fix the outcome of a choice.</para>
    /// <para>When to use: By the source of each stream.</para>
    /// <para>Expected outcome: The value given at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Value { get; } = value;

    /// <summary>The streams that were opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check the purpose and the seed.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: One entry for each stream, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<RandomSequence> Opened { get; } = [];

    /// <summary>How many numbers were drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test check that nothing is drawn without need.</para>
    /// <para>When to use: After a call.</para>
    /// <para>Expected outcome: The total over all streams.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Draws { get; private set; }

    /// <summary>Opens a stream.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the stream and answers the fixed value.</para>
    /// <para>When to use: By the code under test.</para>
    /// <para>Expected outcome: A source that counts each draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stream">The stream.</param>
    public IRandomSource Open(RandomSequence stream)
    {
        Opened.Add(stream);
        return new CountingSource(this);
    }

    /// <summary>The source of one stream.</summary>
    /// <remarks>
    /// <para>Purpose: Counts into its owner.</para>
    /// <para>When to use: By <see cref="Open"/>.</para>
    /// <para>Expected outcome: The fixed value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    private sealed class CountingSource(CountingSources owner) : IRandomSource
    {
        /// <summary>Draws the fixed value.</summary>
        /// <remarks>
        /// <para>Purpose: Counts the draw.</para>
        /// <para>When to use: By the code under test.</para>
        /// <para>Expected outcome: The fixed value.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public double NextDouble()
        {
            owner.Draws++;
            return owner.Value;
        }
    }
}
