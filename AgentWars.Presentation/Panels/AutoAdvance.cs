namespace AgentWars.Presentation.Panels;

/// <summary>Decides when an observer's next turn starts by itself.</summary>
/// <remarks>
/// <para>Purpose: With the footer checkbox ticked, the next turn starts once every commander is ready and playback is over, and only once for each turn.</para>
/// <para>When to use: Each frame while observing.</para>
/// <para>Expected outcome: True once, when the Next turn button would be enabled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AutoAdvance
{
    /// <summary>Tells whether to press Next turn now.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses the button's own state, so playback, resolving and knocked-out seats are already handled.</para>
    /// <para>When to use: Each frame while observing.</para>
    /// <para>Expected outcome: True when the box is ticked, the button is enabled and the turn was not yet asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ready">The button's state.</param>
    /// <param name="ticked">Whether the checkbox is ticked.</param>
    /// <param name="turn">The turn on screen.</param>
    /// <param name="askedTurn">The turn that was last asked for, or 0.</param>
    public static bool ShouldPress(ReadyState ready, bool ticked, int turn, int askedTurn)
    {
        ArgumentNullException.ThrowIfNull(ready);
        return ticked && ready is { IsEnabled: true, Press: ReadyPress.NextTurn } && askedTurn != turn;
    }
}
