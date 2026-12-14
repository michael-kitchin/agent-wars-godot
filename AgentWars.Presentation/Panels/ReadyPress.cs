namespace AgentWars.Presentation.Panels;

/// <summary>What pressing the Ready button does.</summary>
/// <remarks>
/// <para>Purpose: Tells the console which request to send.</para>
/// <para>When to use: Read from <see cref="ReadyState.Press"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReadyPress
{
    /// <summary>Nothing: the button is disabled.</summary>
    /// <remarks>
    /// <para>Purpose: Pressing a disabled button does nothing.</para>
    /// <para>When to use: Resolving, Playback, AI thinking and Next turn that is not ready.</para>
    /// <para>Expected outcome: No request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>Send the drafts as one set and mark the seat ready.</summary>
    /// <remarks>
    /// <para>Purpose: Ready.</para>
    /// <para>When to use: In the Ready state.</para>
    /// <para>Expected outcome: A ready request with the order set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SendReady,

    /// <summary>Take Ready back. The drafts stay.</summary>
    /// <remarks>
    /// <para>Purpose: Un-ready.</para>
    /// <para>When to use: In the Un-ready state.</para>
    /// <para>Expected outcome: An unready request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TakeBack,

    /// <summary>An observer asks for the next turn.</summary>
    /// <remarks>
    /// <para>Purpose: Next turn.</para>
    /// <para>When to use: In the Next turn state, when enabled.</para>
    /// <para>Expected outcome: A ready request for the current turn with no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NextTurn,
}
