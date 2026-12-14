namespace AgentWars.Core.Diplomacy;

/// <summary>The match options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Holds the six choices that control talk between sides, and the two that are fixed when the match starts.</para>
/// <para>When to use: In <see cref="State.MatchSettings.Diplomacy"/>, which every view carries, so every player sees all values.</para>
/// <para>Expected outcome: An immutable value. A match that sets nothing has <see cref="Default"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record DiplomacySettings
{
    /// <summary>The options of a new match.</summary>
    /// <remarks>
    /// <para>Purpose: Names the defaults in one place.</para>
    /// <para>When to use: When a match starts and when a file or request names nothing.</para>
    /// <para>Expected outcome: AI messages on, every kind limited, knocked-out players silent and direct messages private.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static DiplomacySettings Default { get; } = new();

    /// <summary>Whether AI commanders talk to each other.</summary>
    /// <remarks>
    /// <para>Purpose: Turning it off leaves messages between a human and an AI only, and removes agreements.</para>
    /// <para>When to use: Read by the mode and by every gate.</para>
    /// <para>Expected outcome: True by default. It can change during the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AiMessages { get; init; } = true;

    /// <summary>How freely each kind of agreement may be used.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the agreements that commanders may record.</para>
    /// <para>When to use: Read by the caps.</para>
    /// <para>Expected outcome: <see cref="AgreementOptions.Default"/> by default. It can change during the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementOptions Agreements { get; init; } = AgreementOptions.Default;

    /// <summary>Whether a human who is knocked out may still write.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a player who fell keep talking to the others while another human still plays.</para>
    /// <para>When to use: Read when a message is checked. Fixed when the match starts.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOutMayMessage { get; init; }

    /// <summary>Whether direct messages between humans are shown to everyone when the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the hosting player decide whether private talk stays private after the match.</para>
    /// <para>When to use: Read when the match ends. Fixed when the match starts.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RevealDirectMessages { get; init; }
}
