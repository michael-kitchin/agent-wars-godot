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
    /// <summary>The problem with the typed port, or null when there is none to show.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player why the door cannot open with this port.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the Open to players dialog (<c>OpenToPlayersDialog</c>) shows it in place of the firewall note.</para>
    /// <para>Expected outcome: A sentence naming the range 1 to 65535 and the usual port when the port is not empty and not valid; null when it is valid or empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PortProblem { get; init; }

    /// <summary>The problem with the typed password, or null when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player why the door cannot open with this password.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog shows it in place of the firewall note when there is no port problem.</para>
    /// <para>Expected outcome: A sentence naming <see cref="JoinModel.MaxPassword"/> when the password is longer than that; null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? PasswordProblem { get; init; }

    /// <summary>The note about the system's firewall prompt and the router's port forwarding.</summary>
    /// <remarks>
    /// <para>Purpose: Prepares the host player for the firewall prompt and explains what players outside the network need.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog shows it when there is neither a port nor a password problem.</para>
    /// <para>Expected outcome: <see cref="OpenToPlayersModel.FirewallNote"/>, preceded by <see cref="OpenToPlayersModel.ThisComputerNote"/> when the door is limited to this computer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FirewallNote { get; init; }

    /// <summary>The connection warning shown in the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Warns the host player about letting players in.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it from <see cref="OpenToPlayersInput.Warning"/>; the dialog shows it only when <see cref="WarningStrong"/> is true.</para>
    /// <para>Expected outcome: The input's warning, unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>Whether the connection warning shows, which it does while the password is empty.</summary>
    /// <remarks>
    /// <para>Purpose: Draws attention to the warning when the door would open with no password.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog shows the warning label when it is true and hides it when it is false.</para>
    /// <para>Expected outcome: True when the typed password is empty; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool WarningStrong { get; init; }

    /// <summary>The addresses other players join by, empty until the door is open.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the host player the exact lines to pass on to other players.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it from <see cref="OpenToPlayersInput.Addresses"/> and the port; the dialog adds one row for each.</para>
    /// <para>Expected outcome: One <see cref="AddressLine"/> for each own address with the port, an IPv6 address in brackets; empty unless the door is open and the port is valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AddressLine> Addresses { get; init; }

    /// <summary>The line about the state of the door.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host player whether the door is closed, opening, open or failed, and why.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it from <see cref="OpenToPlayersInput.Phase"/>; the dialog shows it and hides the status line when it is null.</para>
    /// <para>Expected outcome: A sentence for every state, so <see cref="OpenToPlayersModel.Of"/> never leaves it null: the busy-port sentence, the failure text or <see cref="OpenToPlayersModel.OpenFailed"/> for the error states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Status { get; init; }

    /// <summary>Whether the status line reports a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the status as an error.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; only tests read it, because the dialog does not color the status line.</para>
    /// <para>Expected outcome: True in <see cref="OpenToPlayersPhase.PortBusy"/> and <see cref="OpenToPlayersPhase.Failed"/>; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StatusIsError { get; init; }

    /// <summary>The label of the one button that opens or closes the door.</summary>
    /// <remarks>
    /// <para>Purpose: Lets one button both open and close the door.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog puts it on the button.</para>
    /// <para>Expected outcome: <see cref="OpenToPlayersModel.CloseLabel"/> while the door is open; <see cref="OpenToPlayersModel.OpenLabel"/> otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ButtonLabel { get; init; }

    /// <summary>Whether the open or close button can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Stops an open with a bad port or password, and any press while the door is opening.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog disables the button when it is false.</para>
    /// <para>Expected outcome: True while the door is open, or while it is closed, failed or on a busy port with a valid port and password; false while opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanPress { get; init; }

    /// <summary>Whether the port and password fields can be edited.</summary>
    /// <remarks>
    /// <para>Purpose: Locks the fields while the door is opening or open, so the shown values match the listener.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog sets both fields' editable flag from it.</para>
    /// <para>Expected outcome: True in <see cref="OpenToPlayersPhase.Closed"/>, <see cref="OpenToPlayersPhase.PortBusy"/> and <see cref="OpenToPlayersPhase.Failed"/>; false otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool FieldsEditable { get; init; }

    /// <summary>The note on what closing the door does, or null while the door is not open.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host player that closing keeps connected players but stops anyone joining or coming back.</para>
    /// <para>When to use: <see cref="OpenToPlayersModel.Of"/> sets it; the dialog shows it and hides that line when it is null.</para>
    /// <para>Expected outcome: <see cref="OpenToPlayersModel.ClosingNote"/> while the door is open; null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? ClosingNote { get; init; }
}
