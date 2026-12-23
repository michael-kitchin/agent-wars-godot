namespace AgentWars.Presentation.Network;

/// <summary>What the join screen holds.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="JoinModel"/>: the three fields, the connection's stage, a refusal that is on show, and the warning text.</para>
/// <para>When to use: Built by the screen each time a field or the stage changes, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record JoinInput
{
    /// <summary>The player's name, as typed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the player's name, as typed.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The host's address, as typed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the host's address, as typed.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Address { get; init; }

    /// <summary>The password, as typed. It is only measured here, and never copied into a text.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the password, as typed. It is only measured here, and never copied into a text.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Password { get; init; }

    /// <summary>The stage of the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the stage of the connection.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required JoinPhase Phase { get; init; }

    /// <summary>The sentence of the last refusal or failure, or null. The connection's own sentences are passed in as they are.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sentence of the last refusal or failure, or null. The connection's own sentences are passed in as they are.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Refusal { get; init; }

    /// <summary>The attempt number while <see cref="JoinPhase.Reconnecting"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the attempt number while <see cref="JoinPhase.Reconnecting"/>.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Attempt { get; init; }

    /// <summary>The connection warning, passed in as a string because this project cannot see the host's.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the connection warning, passed in as a string because this project cannot see the host's.</para>
    /// <para>When to use: Set it when a <see cref="JoinInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }
}
