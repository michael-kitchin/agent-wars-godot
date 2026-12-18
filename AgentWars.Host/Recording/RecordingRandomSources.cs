using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Randomness;

namespace AgentWars.Host.Recording;

/// <summary>Random sources that keep every draw, for a match that was asked to keep full detail.</summary>
/// <remarks>
/// <para>Purpose: Wraps the real sources so each stream that is opened and each number that is drawn can be written to the match file.</para>
/// <para>When to use: Made before the match is opened, only when full detail is on. Nothing is wrapped otherwise.</para>
/// <para>Expected outcome: The numbers are the wrapped sources' own. <see cref="Take"/> returns what was drawn since its last call.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="inner">The sources that give the numbers.</param>
internal sealed class RecordingRandomSources(IRandomSources inner) : IRandomSources
{
    /// <summary>Guards the lists, because the sources can be used from any thread.</summary>
    private readonly Lock _gate = new();

    /// <summary>Every stream that was opened in this run, in order.</summary>
    private readonly List<RandomSequence> _streams = [];

    /// <summary>The draws since the last <see cref="Take"/>, with the place of their stream.</summary>
    private readonly List<(int Stream, double Value)> _draws = [];

    /// <summary>The place of the first stream that was opened since the last <see cref="Take"/>.</summary>
    private int _first;

    /// <inheritdoc />
    public IRandomSource Open(RandomSequence stream)
    {
        IRandomSource source = inner.Open(stream);
        lock (_gate)
        {
            _streams.Add(stream);
            return new Tap(this, source, _streams.Count - 1);
        }
    }

    /// <summary>Takes the draws made since the last call.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the recorder the streams and draws of one step.</para>
    /// <para>When to use: At each write.</para>
    /// <para>Expected outcome: Null when nothing was opened or drawn. Otherwise the streams opened since the last call, and any older stream that drew since, with the draws renumbered to match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RandomDrawsFacts? Take()
    {
        lock (_gate)
        {
            if (_streams.Count == _first && _draws.Count == 0)
            {
                return null;
            }

            SortedSet<int> used = [.. Enumerable.Range(_first, _streams.Count - _first), .. _draws.Select(draw => draw.Stream)];
            Dictionary<int, int> renumbered = used.Select((global, local) => (global, local)).ToDictionary(pair => pair.global, pair => pair.local);
            ImmutableArray<RandomStreamFacts> streams = [.. used.Select(global => Describe(_streams[global]))];
            ImmutableArray<double[]> draws = [.. _draws.Select(draw => new[] { renumbered[draw.Stream], draw.Value })];
            _first = _streams.Count;
            _draws.Clear();
            return new RandomDrawsFacts(streams, draws);
        }
    }

    /// <summary>Names a stream in the form of the replay log.</summary>
    /// <remarks>
    /// <para>Purpose: The replay log starts a purpose with a small letter.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: The purpose, the seed and the skipped draws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static RandomStreamFacts Describe(RandomSequence stream)
    {
        string name = stream.Purpose.ToString();
        return new RandomStreamFacts(char.ToLower(name[0], CultureInfo.InvariantCulture) + name[1..], stream.Seed, stream.SkippedDraws);
    }

    /// <summary>Keeps one draw.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the list is the order of the draws.</para>
    /// <para>When to use: By the wrapped sources.</para>
    /// <para>Expected outcome: The draw waits for the next <see cref="Take"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Record(int stream, double value)
    {
        lock (_gate)
        {
            _draws.Add((stream, value));
        }
    }

    /// <summary>A source that passes its numbers on and keeps them.</summary>
    /// <remarks>
    /// <para>Purpose: The match draws through it without noticing.</para>
    /// <para>When to use: One for each opened stream.</para>
    /// <para>Expected outcome: The numbers of the source it wraps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Tap(RecordingRandomSources owner, IRandomSource source, int index) : IRandomSource
    {
        /// <summary>Draws the next number.</summary>
        /// <remarks>
        /// <para>Purpose: Keeps the number after the wrapped source gave it.</para>
        /// <para>When to use: By the rules of the game.</para>
        /// <para>Expected outcome: The wrapped source's number, unchanged.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public double NextDouble()
        {
            double value = source.NextDouble();
            owner.Record(index, value);
            return value;
        }
    }
}
