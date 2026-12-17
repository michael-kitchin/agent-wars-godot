using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the wait for a point on the screen to stop moving.</summary>
/// <remarks>
/// <para>Purpose: A popup opened after a camera glide must wait for the glide's length and for stillness.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A point settles only after the least time and two still frames.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SettledPointTests
{
    /// <summary>A point that keeps moving is not settled.</summary>
    /// <remarks>
    /// <para>Purpose: The glide is not over while the hex still moves.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: False on every frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMovingPointIsNotSettled()
    {
        var watch = new SettledPoint(0.5);
        for (int frame = 0; frame < 10; frame++)
        {
            Assert.False(watch.Feed((frame * 10.0, 5.0), 0.1));
        }
    }

    /// <summary>The same point twice after the least time is settled.</summary>
    /// <remarks>
    /// <para>Purpose: The normal end of a glide.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True on the second still frame past the least time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSamePointTwiceAfterTheLeastTimeIsSettled()
    {
        var watch = new SettledPoint(0.5);
        Assert.False(watch.Feed((100, 50), 0.2));
        Assert.False(watch.Feed((100, 50), 0.2));
        Assert.True(watch.Feed((100.5, 50.5), 0.2));
    }

    /// <summary>A still point before the least time is not settled.</summary>
    /// <remarks>
    /// <para>Purpose: An eased glide barely moves in its first frames.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: False until the time has passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStillPointBeforeTheLeastTimeIsNotSettled()
    {
        var watch = new SettledPoint(0.5);
        Assert.False(watch.Feed((100, 50), 0.1));
        Assert.False(watch.Feed((100, 50), 0.1));
        Assert.False(watch.Feed((100, 50), 0.1));
    }

    /// <summary>A missing point forgets the last point and reset starts the time again.</summary>
    /// <remarks>
    /// <para>Purpose: A hex off the screen cannot count as still, and a new wait starts from nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Needs two points after a null, and the time after a reset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANullPointForgetsTheLastPointAndResetStartsTheTimeAgain()
    {
        var watch = new SettledPoint(0.5);
        Assert.False(watch.Feed((100, 50), 0.6));
        Assert.False(watch.Feed(null, 0.1));
        Assert.False(watch.Feed((100, 50), 0.1));
        Assert.True(watch.Feed((100, 50), 0.1));
        watch.Reset();
        Assert.False(watch.Feed((100, 50), 0.1));
        Assert.False(watch.Feed((100, 50), 0.1));
    }
}
