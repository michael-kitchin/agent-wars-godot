using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Random sources that answer from a list of draws.</summary>
/// <remarks>
/// <para>Purpose: A test replays the draws that the reference made, in order, for any stream that the code opens.</para>
/// <para>When to use: In the tests that store a round of talks against the exported draws.</para>
/// <para>Expected outcome: Each draw is given once in order. A draw that is asked for past the end throws, and <see cref="Left"/> counts the draws that were not used.</para>
/// <para>Exceptions: An invalid operation exception when a draw is asked for past the end.</para>
/// </remarks>
/// <param name="draws">The draws in the order they are asked for.</param>
internal sealed class ListedSources(IEnumerable<double> draws) : IRandomSources
{
    /// <summary>The draws that are still to be given.</summary>
    private readonly Queue<double> _draws = new(draws);

    /// <summary>The number of draws that were not asked for.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test fail on a draw that was left over.</para>
    /// <para>When to use: After the code under test has run.</para>
    /// <para>Expected outcome: Zero when every draw was used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Left => _draws.Count;

    /// <summary>Opens a stream that gives the next draws.</summary>
    /// <remarks>
    /// <para>Purpose: Every stream shares the one list, in the order the draws are asked for.</para>
    /// <para>When to use: By the code under test.</para>
    /// <para>Expected outcome: A source that takes from the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stream">The stream, which is not checked.</param>
    public IRandomSource Open(RandomSequence stream) => new ListedSource(_draws);

    /// <summary>One stream of the list.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the next draw of the shared list.</para>
    /// <para>When to use: Made by <see cref="Open"/>.</para>
    /// <para>Expected outcome: The next draw.</para>
    /// <para>Exceptions: An invalid operation exception when the list is empty.</para>
    /// </remarks>
    /// <param name="draws">The shared list.</param>
    private sealed class ListedSource(Queue<double> draws) : IRandomSource
    {
        /// <summary>Gives the next draw.</summary>
        /// <remarks>
        /// <para>Purpose: Replays the exported draw.</para>
        /// <para>When to use: By the code under test.</para>
        /// <para>Expected outcome: A number from zero up to one.</para>
        /// <para>Exceptions: An invalid operation exception when the list is empty.</para>
        /// </remarks>
        public double NextDouble() => draws.Count > 0 ? draws.Dequeue() : throw new InvalidOperationException("A draw was asked for after the exported draws ran out.");
    }
}
