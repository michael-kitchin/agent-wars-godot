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
    private readonly Lock _gate = new();

    private readonly List<RandomSequence> _streams = [];

    private readonly List<(int Stream, double Value)> _draws = [];

    private int _first;

    private int _taken;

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
            if (_streams.Count == _first && _draws.Count == _taken)
            {
                return null;
            }

            SortedSet<int> used = [.. Enumerable.Range(_first, _streams.Count - _first), .. _draws.Skip(_taken).Select(draw => draw.Stream)];
            Dictionary<int, int> renumbered = used.Select((global, local) => (global, local)).ToDictionary(pair => pair.global, pair => pair.local);
            ImmutableArray<RandomStreamFacts> streams = [.. used.Select(global => Describe(_streams[global]))];
            ImmutableArray<double[]> draws = [.. _draws.Skip(_taken).Select(draw => new[] { renumbered[draw.Stream], draw.Value })];
            _first = _streams.Count;
            _taken = _draws.Count;
            return new RandomDrawsFacts(streams, draws);
        }
    }

    private static RandomStreamFacts Describe(RandomSequence stream)
    {
        string name = stream.Purpose.ToString();
        return new RandomStreamFacts(char.ToLower(name[0], CultureInfo.InvariantCulture) + name[1..], stream.Seed, stream.SkippedDraws);
    }

    private void Record(int stream, double value)
    {
        lock (_gate)
        {
            _draws.Add((stream, value));
        }
    }

    private sealed class Tap(RecordingRandomSources owner, IRandomSource source, int index) : IRandomSource
    {
        public double NextDouble()
        {
            double value = source.NextDouble();
            owner.Record(index, value);
            return value;
        }
    }
}
