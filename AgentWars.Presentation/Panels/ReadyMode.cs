namespace AgentWars.Presentation.Panels;

/// <summary>The four states of the Ready button, and the observer's Next turn.</summary>
/// <remarks>
/// <para>Purpose: Names which of the button's states the console shows.</para>
/// <para>When to use: Read from <see cref="ReadyState.Mode"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReadyMode
{
    /// <summary>Pressing sends the drafts and marks this seat ready.</summary>
    /// <remarks>
    /// <para>Purpose: Planning.</para>
    /// <para>When to use: While this seat has not pressed Ready.</para>
    /// <para>Expected outcome: A check mark and Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ready,

    /// <summary>Pressing takes Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Waiting.</para>
    /// <para>When to use: While this seat is ready and the turn has not resolved.</para>
    /// <para>Expected outcome: Un-ready, with how long others are expected to take.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Unready,

    /// <summary>The host is resolving the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing can be edited.</para>
    /// <para>When to use: Between Ready of the last seat and the arrival of the playback.</para>
    /// <para>Expected outcome: A disabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Resolving,

    /// <summary>The turn plays back on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing can be edited.</para>
    /// <para>When to use: While a playback runs.</para>
    /// <para>Expected outcome: A disabled button with the turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Playback,

    /// <summary>An observer asks for the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Observers have no orders to send.</para>
    /// <para>When to use: While observing.</para>
    /// <para>Expected outcome: Next turn, enabled when every commander is ready and playback is over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NextTurn,

    /// <summary>A commander is still planning, so Ready cannot be pressed yet.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables Ready while an AI commander is thinking.</para>
    /// <para>When to use: While this seat has not pressed Ready and an AI seat has not answered.</para>
    /// <para>Expected outcome: A disabled button that reads "AI: m:ss (xn)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AiThinking,
}
