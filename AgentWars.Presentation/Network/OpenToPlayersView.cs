using System.Collections.Immutable;

namespace AgentWars.Presentation.Network;

/// <summary>Everything the Open to players dialog shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The problems, notes, addresses and button state of the dialog.</para>
/// <para>When to use: Built by <see cref="OpenToPlayersModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OpenToPlayersView
{
    /// <summary>What is wrong with the port, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what is wrong with the port, or null.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PortProblem { get; init; }

    /// <summary>What is wrong with the password, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies what is wrong with the password, or null.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PasswordProblem { get; init; }

    /// <summary>The note about the firewall and the router.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the note about the firewall and the router.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FirewallNote { get; init; }

    /// <summary>The connection warning.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the connection warning.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>Whether the warning stands out, which it does while the password is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the warning stands out, which it does while the password is empty.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool WarningStrong { get; init; }

    /// <summary>The addresses to join by, empty until the door is open.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the addresses to join by, empty until the door is open.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AddressLine> Addresses { get; init; }

    /// <summary>The line about the door, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line about the door, or null.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Status { get; init; }

    /// <summary>Whether the status is a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the status is a failure.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StatusIsError { get; init; }

    /// <summary>The label of the one button that opens or closes the door.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the label of the one button that opens or closes the door.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ButtonLabel { get; init; }

    /// <summary>Whether the button works.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the button works.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanPress { get; init; }

    /// <summary>Whether the port and the password can be edited.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the port and the password can be edited.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FieldsEditable { get; init; }

    /// <summary>The sentence to show before the door is closed, or null while it is closed.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the sentence to show before the door is closed, or null while it is closed.</para>
    /// <para>When to use: Set it when a <see cref="OpenToPlayersView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? ClosingNote { get; init; }
}
