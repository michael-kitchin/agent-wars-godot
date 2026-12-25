using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests for the rule that skips a waiting view.</summary>
/// <remarks>
/// <para>Purpose: A skipped view must never take something that is shown once with it.</para>
/// <para>When to use: After a change to the rule or to what a view carries.</para>
/// <para>Expected outcome: Only a plain pair of one moment skips.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WaitingViewsTests
{
    private static readonly WaitingViewFacts Plain = new() { Turn = 3, Viewer = new SeatId(1), Observing = false, Phase = MatchPhase.Planning, HasPlayback = false, HasMarks = false, IsResult = false };

    /// <summary>Two plain views of one turn and viewer skip the older.</summary>
    [Fact]
    public void TwoPlainViewsSkipTheOlder() => Assert.True(WaitingViews.CanSkip(Plain, Plain));

    /// <summary>Any difference of turn, viewer, observing state or phase keeps both.</summary>
    [Fact]
    public void ADifferentMomentKeepsBoth()
    {
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { Turn = 4 }));
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { Viewer = null }));
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { Observing = true }));
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { Phase = MatchPhase.Ended }));
    }

    /// <summary>What the older view alone shows keeps it.</summary>
    [Fact]
    public void WhatOnlyTheOlderShowsKeepsIt()
    {
        Assert.False(WaitingViews.CanSkip(Plain with { HasPlayback = true }, Plain));
        Assert.False(WaitingViews.CanSkip(Plain with { HasMarks = true }, Plain));
        Assert.False(WaitingViews.CanSkip(Plain with { IsResult = true }, Plain));
    }

    /// <summary>A newer view that plays or ends the match keeps the one before it.</summary>
    [Fact]
    public void ANewerPlaybackOrResultKeepsTheOlder()
    {
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { HasPlayback = true }));
        Assert.False(WaitingViews.CanSkip(Plain, Plain with { IsResult = true }));
    }
}
