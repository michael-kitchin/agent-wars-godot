using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Selection;

/// <summary>Holds a popup step until the camera has finished gliding to its hex.</summary>
/// <remarks>
/// <para>Purpose: A list such as the Build tab sends the camera to a hex and wants its popup there. The popup layer places a popup at a fixed point, so the step waits for the glide's length and for the hex's screen point to stand still.</para>
/// <para>When to use: The build host keeps one, begins it when a list picks hexes and polls it each frame.</para>
/// <para>Expected outcome: <see cref="Poll"/> gives the step once, when the glide is over, and nothing before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ListedPopupWait
{
    /// <summary>Tells when the hex's screen point is still.</summary>
    private readonly SettledPoint _settle;

    /// <summary>Makes a wait.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the least time to wait, which is the glide's length.</para>
    /// <para>When to use: Once, by the build host.</para>
    /// <para>Expected outcome: A wait with nothing waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="leastSeconds">The least time to wait, in seconds.</param>
    public ListedPopupWait(double leastSeconds) => _settle = new SettledPoint(leastSeconds);

    /// <summary>The step that waits, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host see what it waits for.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The step set by <see cref="Begin"/> until it is polled out or dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BuildStep? Waiting { get; private set; }

    /// <summary>Starts waiting for a step.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces any step that waited before.</para>
    /// <para>When to use: When a list picks hexes.</para>
    /// <para>Expected outcome: The step waits, with the time waited at zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void Begin(BuildStep step)
    {
        Waiting = step;
        _settle.Reset();
    }

    /// <summary>Forgets the waiting step.</summary>
    /// <remarks>
    /// <para>Purpose: A marker press, a close, a lost hex or the end of planning cancels the wait.</para>
    /// <para>When to use: By every path that changes the popup or the selection.</para>
    /// <para>Expected outcome: Nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Drop()
    {
        Waiting = null;
        _settle.Reset();
    }

    /// <summary>Takes one frame of the wait.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the hex's screen point and the frame's time to the stillness check.</para>
    /// <para>When to use: Each frame while a step waits.</para>
    /// <para>Expected outcome: The step once the glide is over, and the wait ends. Null before that and when nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">Where the step's hex is on the screen, or null.</param>
    /// <param name="seconds">The frame's time in seconds.</param>
    public BuildStep? Poll((double X, double Y)? point, double seconds)
    {
        if (Waiting is not { } step || !_settle.Feed(point, seconds))
        {
            return null;
        }

        Drop();
        return step;
    }
}
