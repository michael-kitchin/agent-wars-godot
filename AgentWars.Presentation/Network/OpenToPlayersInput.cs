namespace AgentWars.Presentation.Network;

/// <summary>What the Open to players dialog holds.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="OpenToPlayersModel"/>.</para>
/// <para>When to use: Built by the dialog each time a field or the door changes, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OpenToPlayersInput
{
    /// <summary>The port, as typed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the port, as typed.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Port { get; init; }

    /// <summary>The password, as typed. It is only measured here.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the password, as typed. It is only measured here.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Password { get; init; }

    /// <summary>The state of the door.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the state of the door.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OpenToPlayersPhase Phase { get; init; }

    /// <summary>The computer's own addresses, as <c>OwnAddresses</c> gives them, with no lookup of a public one.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the computer's own addresses, as <c>OwnAddresses</c> gives them, with no lookup of a public one.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<string> Addresses { get; init; }

    /// <summary>Whether the launch option limits the door to this computer, so that no other address can reach it.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the launch option limits the door to this computer, so that no other address can reach it.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ThisComputerOnly { get; init; }

    /// <summary>The connection warning, passed in as a string.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the connection warning, passed in as a string.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>The sentence of a failure that is not a busy port, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sentence of a failure that is not a busy port, or null.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? FailureText { get; init; }
}
