namespace AgentWars.Presentation.Panels;

/// <summary>Which dialog the end of a turn calls for.</summary>
/// <remarks>
/// <para>Purpose: After a turn's playback, a knocked-out seat is told so, and a finished match is announced.</para>
/// <para>When to use: Returned by <see cref="EndDialogs.Which"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum EndDialog
{
    /// <summary>No dialog.</summary>
    None,

    /// <summary>This seat was knocked out and the match goes on.</summary>
    KnockedOut,

    /// <summary>The match is over.</summary>
    MatchOver,
}
