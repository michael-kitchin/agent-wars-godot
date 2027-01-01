namespace AgentWars.Presentation.Battles;

/// <summary>Tells which presses of Escape leave a battle that the client only watches.</summary>
/// <remarks>
/// <para>Purpose: The key is read once each frame, after a popup or the replay of the beats has already taken the press and closed, so the press must be remembered as theirs.</para>
/// <para>When to use: One for a match. Call <see cref="Take"/> each frame while a battle is on screen.</para>
/// <para>Expected outcome: One answer of true for each press that nothing else was using.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WatchEscape
{
    /// <summary>Whether Escape was down at the last frame.</summary>
    /// <remarks>
    /// <para>Purpose: A held key counts once.</para>
    /// <para>When to use: By <see cref="Take"/> and <see cref="Used"/>.</para>
    /// <para>Expected outcome: The last state of the key, or true after <see cref="Used"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _down;

    /// <summary>Whether a popup or dialog was open at the last frame.</summary>
    /// <remarks>
    /// <para>Purpose: A popup closes on the key's event, before the frame that reads the key, so it is already gone then.</para>
    /// <para>When to use: By <see cref="Take"/>.</para>
    /// <para>Expected outcome: The last frame's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _busy;

    /// <summary>Reads one frame of the key.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether this press leaves the watched battle.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True on the frame the key goes down, while watching, with nothing open now or at the frame before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="down">Whether Escape is down.</param>
    /// <param name="watching">Whether the client watches the battle on screen.</param>
    /// <param name="busy">Whether a popup, a dialog or the replay of the beats takes Escape first.</param>
    public bool Take(bool down, bool watching, bool busy)
    {
        bool pressed = down && !_down && watching && !busy && !_busy;
        _down = down;
        _busy = busy;
        return pressed;
    }

    /// <summary>Marks the present press as used by something else.</summary>
    /// <remarks>
    /// <para>Purpose: The replay of the beats leaves on Escape before the frame reads the key.</para>
    /// <para>When to use: When something else acted on Escape.</para>
    /// <para>Expected outcome: No press is seen until the key has been released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Used() => _down = true;
}
