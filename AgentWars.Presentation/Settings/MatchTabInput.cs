namespace AgentWars.Presentation.Settings;

/// <summary>What the Match tab needs to know besides the options themselves.</summary>
/// <remarks>
/// <para>Purpose: Says whether the tab is of a match in play and whether its player may change options and may do so now.</para>
/// <para>When to use: By the client for every view, playback and refusal.</para>
/// <para>Expected outcome: An immutable value. A replay is not live, so it shows no row of the options for messages and agreements, and none can change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MatchTabInput
{
    /// <summary>Whether the tab is of a match in play and not a replay.</summary>
    /// <remarks>
    /// <para>Purpose: A replay's view does not carry the options for messages and agreements, so their rows are left out.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True for a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Live { get; init; } = true;

    /// <summary>Whether the view says that this client may change options.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat, or the local observer of a match with no human, may.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: False for every other client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChange { get; init; }

    /// <summary>Whether a playback runs, a turn resolves or the match is over.</summary>
    /// <remarks>
    /// <para>Purpose: The reference locks the fields then and says they can change while a turn is planned.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True locks every row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Locked { get; init; }

    /// <summary>Whether opponent planning is on.</summary>
    /// <remarks>
    /// <para>Purpose: The locked Auto-start AI check shows it, as the reference's dialog does.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True while planning is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AutoStart { get; init; }

    /// <summary>Whether the rows are open.</summary>
    /// <remarks>
    /// <para>Purpose: The host seat changes options only while it plans a turn.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True when the client may change options and nothing locks them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Editable => Live && CanChange && !Locked && !Dedicated;

    /// <summary>Whether the match is played between computers.</summary>
    /// <remarks>
    /// <para>Purpose: The options for several humans (the turn timer, dropped players, the pause) have a section only in such a match.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True for a joined client and for a match that this game hosts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Network { get; init; }

    /// <summary>Whether a dedicated host runs the match.</summary>
    /// <remarks>
    /// <para>Purpose: A dedicated host has no seat that may change the options, so every row is locked for everyone and the note says why.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True locks every row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Dedicated { get; init; }
}
