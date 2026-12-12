using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>Opens generators that return a recorded log's numbers and refuse anything that differs from it.</summary>
/// <remarks>
/// <para>Purpose: Lets a test run the port's rules against a recorded match and fail on the first stream or draw that is not the reference's.</para>
/// <para>When to use: In tests only. Call <see cref="AssertFinished"/> at the end to catch recorded streams and draws that were never used.</para>
/// <para>Expected outcome: The n-th stream opened is the n-th recorded stream, and draws come back in the order of the whole log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="log">The recorded streams and draws.</param>
public sealed class ReplayRandomSources(RandomDrawLog log) : IRandomSources
{
    /// <summary>The number of streams opened so far.</summary>
    /// <remarks>
    /// <para>Purpose: Says which recorded stream the next <see cref="Open"/> must match.</para>
    /// <para>When to use: By <see cref="Open"/> and <see cref="AssertFinished"/>.</para>
    /// <para>Expected outcome: Starts at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _opened;

    /// <summary>The number of draws taken so far.</summary>
    /// <remarks>
    /// <para>Purpose: Says which recorded draw comes next, across all streams.</para>
    /// <para>When to use: By <see cref="Take"/> and <see cref="AssertFinished"/>.</para>
    /// <para>Expected outcome: Starts at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _drawn;

    /// <summary>Opens the next recorded stream.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the requested stream is the recorded one, then returns a source that serves its draws.</para>
    /// <para>When to use: Once when a rule starts a stream.</para>
    /// <para>Expected outcome: A source tied to the stream's place in the log. Skipped draws are not in the log, so none are drawn.</para>
    /// </remarks>
    /// <param name="stream">The stream the port asks for.</param>
    /// <exception cref="InvalidOperationException">The stream differs from the recorded one, or every recorded stream is already open.</exception>
    public IRandomSource Open(RandomSequence stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        GameLog.Debug("Replay opens stream {0} as {1}", _opened, stream.Purpose);
        if (_opened >= log.Streams.Length)
        {
            throw new InvalidOperationException($"The log has {log.Streams.Length} streams, and a further one was opened: {Describe(stream)}.");
        }

        RandomSequence expected = log.Streams[_opened];
        if (expected != stream)
        {
            throw new InvalidOperationException($"Stream {_opened} is {Describe(expected)} in the log, but the port opened {Describe(stream)}.");
        }

        return new ReplaySource(this, _opened++);
    }

    /// <summary>Checks that the replay used the whole log.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a port that stopped drawing early or never opened a recorded stream.</para>
    /// <para>When to use: At the end of a replay test.</para>
    /// <para>Expected outcome: Returns when every stream is open and every draw is taken.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">A stream or a draw is left over.</exception>
    public void AssertFinished()
    {
        GameLog.Debug("Replay checks that the log is used up");
        if (_opened != log.Streams.Length)
        {
            throw new InvalidOperationException($"{log.Streams.Length - _opened} recorded streams were never opened.");
        }

        if (_drawn != log.Draws.Length)
        {
            throw new InvalidOperationException($"{log.Draws.Length - _drawn} recorded draws were never taken.");
        }
    }

    /// <summary>Takes the next recorded draw for a stream.</summary>
    /// <remarks>
    /// <para>Purpose: Enforces the global order of draws across streams.</para>
    /// <para>When to use: By a replay source when it is asked for a number.</para>
    /// <para>Expected outcome: The recorded value.</para>
    /// </remarks>
    /// <param name="streamIndex">The stream that is drawing.</param>
    /// <exception cref="InvalidOperationException">The log is used up, or its next draw belongs to another stream.</exception>
    private double Take(int streamIndex)
    {
        if (_drawn >= log.Draws.Length)
        {
            throw new InvalidOperationException($"Stream {streamIndex} drew past the end of the log, which has {log.Draws.Length} draws.");
        }

        RandomDraw next = log.Draws[_drawn];
        if (next.StreamIndex != streamIndex)
        {
            throw new InvalidOperationException(
                $"Draw {_drawn} in the log is from stream {next.StreamIndex} ({Describe(log.Streams[next.StreamIndex])}), but stream {streamIndex} ({Describe(log.Streams[streamIndex])}) drew.");
        }

        _drawn++;
        return next.Value;
    }

    /// <summary>Describes a stream for an error message.</summary>
    /// <remarks>
    /// <para>Purpose: Names the purpose, seed and skip count so a mismatch can be read.</para>
    /// <para>When to use: In exception messages.</para>
    /// <para>Expected outcome: Text such as <c>Combat seed 5 skipping 0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stream">The stream to describe.</param>
    private static string Describe(RandomSequence stream) =>
        string.Create(CultureInfo.InvariantCulture, $"{stream.Purpose} seed {(stream.Seed?.ToString(CultureInfo.InvariantCulture) ?? "none")} skipping {stream.SkippedDraws}");

    /// <summary>A source that serves the recorded draws of one stream.</summary>
    /// <remarks>
    /// <para>Purpose: Asks the replay for the next draw in log order on behalf of one stream.</para>
    /// <para>When to use: Made by <see cref="Open"/>.</para>
    /// <para>Expected outcome: The recorded values of its stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The replay that holds the log.</param>
    /// <param name="index">The stream's place in the log.</param>
    private sealed class ReplaySource(ReplayRandomSources owner, int index) : IRandomSource
    {
        /// <summary>Draws the next recorded number.</summary>
        /// <returns>The value from the log.</returns>
        public double NextDouble() => owner.Take(index);
    }
}
