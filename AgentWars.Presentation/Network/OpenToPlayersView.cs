using System.Collections.Immutable;

namespace AgentWars.Presentation.Network;

/// <summary>Everything the Open to players dialog shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The problems, notes, addresses and button state of the dialog.</para>
/// <para>When to use: Built by <see cref="OpenToPlayersModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PortProblem">What is wrong with the port, or null.</param>
/// <param name="PasswordProblem">What is wrong with the password, or null.</param>
/// <param name="FirewallNote">The note about the firewall and the router.</param>
/// <param name="Warning">The connection warning.</param>
/// <param name="WarningStrong">Whether the warning stands out, which it does while the password is empty.</param>
/// <param name="Addresses">The addresses to join by, empty until the door is open.</param>
/// <param name="Status">The line about the door, or null.</param>
/// <param name="StatusIsError">Whether the status is a failure.</param>
/// <param name="ButtonLabel">The label of the one button that opens or closes the door.</param>
/// <param name="CanPress">Whether the button works.</param>
/// <param name="FieldsEditable">Whether the port and the password can be edited.</param>
/// <param name="ClosingNote">The sentence to show before the door is closed, or null while it is closed.</param>
public sealed record OpenToPlayersView(
    string? PortProblem,
    string? PasswordProblem,
    string FirewallNote,
    string Warning,
    bool WarningStrong,
    ImmutableArray<AddressLine> Addresses,
    string? Status,
    bool StatusIsError,
    string ButtonLabel,
    bool CanPress,
    bool FieldsEditable,
    string? ClosingNote);
