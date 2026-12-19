using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;

namespace AgentWars.Host.Recording;

/// <summary>The choice to keep every prompt, reply and random draw of one run in the match file.</summary>
/// <remarks>
/// <para>Purpose: Holds the recording random sources that must exist before the match is opened, and tells the session that full detail is on.</para>
/// <para>When to use: Made by the host's entry points when <c>--full-detail on</c> or the client's <c>full-detail=on</c> is given. Nothing is made when it is off.</para>
/// <para>Expected outcome: Counts for one run only and is not stored as a setting. The match file's start event says that it was on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FullDetail
{
    /// <summary>Makes the recording sources.</summary>
    /// <remarks>
    /// <para>Purpose: Only <see cref="When"/> and <see cref="Over"/> make the choice.</para>
    /// <para>When to use: By <see cref="When"/> and <see cref="Over"/>.</para>
    /// <para>Expected outcome: Sources that give the numbers of the inner sources and keep them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The sources that give the numbers.</param>
    private FullDetail(IRandomSources inner)
    {
        Sources = new RecordingRandomSources(inner);
    }

    /// <summary>Makes the choice over sources that are not the seeded ones.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test keep the draws of a run whose unseeded purposes take their numbers from a log.</para>
    /// <para>When to use: Only in tests. The host's entry points use <see cref="When"/>.</para>
    /// <para>Expected outcome: A choice that records the draws of the inner sources. It logs nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The sources that give the numbers.</param>
    internal static FullDetail Over(IRandomSources inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        return new FullDetail(inner);
    }

    /// <summary>The random sources that keep their draws.</summary>
    /// <remarks>
    /// <para>Purpose: The match must draw from these for its draws to be kept.</para>
    /// <para>When to use: Pass them to the hosted match.</para>
    /// <para>Expected outcome: The numbers of a seeded source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal RecordingRandomSources Sources { get; }

    /// <summary>Makes the choice, or none.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where the switch becomes an object, so it is logged once.</para>
    /// <para>When to use: Before the match opens.</para>
    /// <para>Expected outcome: Null when off. Otherwise the choice, after one log line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether full detail was asked for.</param>
    public static FullDetail? When(bool on)
    {
        if (!on)
        {
            return null;
        }

        GameLog.Info("Full detail is on: this match file will hold every prompt, reply and random draw");
        return new FullDetail(new SeededRandomSources());
    }

    /// <summary>Gives the sources that the match should draw from.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each site write one line instead of a branch.</para>
    /// <para>When to use: Where a hosted match is made.</para>
    /// <para>Expected outcome: The recording sources when full detail is on, plain seeded sources otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="detail">The choice, or null.</param>
    public static IRandomSources SourcesFor(FullDetail? detail) => detail is null ? new SeededRandomSources() : detail.Sources;
}
