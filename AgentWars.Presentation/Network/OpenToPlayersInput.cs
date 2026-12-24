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
    /// <summary>The port as typed in the port field.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the port problem shows, whether the door can be opened, and the port in each address to join by.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it from its port field; <see cref="OpenToPlayersModel.Of"/> parses it.</para>
    /// <para>Expected outcome: The raw text. A whole number from 1 to 65535 is valid; empty shows no problem but keeps the door from opening; any other text shows the port problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Port { get; init; }

    /// <summary>The password as typed in the password field.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the password problem and the strong warning show. Only its length is read here.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it from its password field; <see cref="OpenToPlayersModel.Of"/> compares its length with <see cref="JoinModel.MaxPassword"/>.</para>
    /// <para>Expected outcome: Empty makes the warning stand out; more than <see cref="JoinModel.MaxPassword"/> characters shows the password problem and keeps the door from opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Password { get; init; }

    /// <summary>The state of the door that lets players in.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the status line, the button's label and whether the fields and the button work.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it from the lobby's report of the listener; <see cref="OpenToPlayersModel.Of"/> reads it.</para>
    /// <para>Expected outcome: <see cref="OpenToPlayersPhase.Open"/> lists the addresses and offers to close; <see cref="OpenToPlayersPhase.Opening"/> locks everything; the other states leave the fields editable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OpenToPlayersPhase Phase { get; init; }

    /// <summary>The computer's own addresses, as <c>OwnAddresses</c> gives them, with no lookup of a public one.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the addresses that the dialog lists for other players to join by.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it; <see cref="OpenToPlayersModel.Of"/> joins each with the port while the door is open.</para>
    /// <para>Expected outcome: Host names or IP addresses without a port, in the order given; an IPv6 address is shown in brackets. Empty lists nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IReadOnlyList<string> Addresses { get; init; }

    /// <summary>Whether the launch option limits the door to this computer, so that no other address can reach it.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the firewall note and the open status to say that only this computer can join.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it; <see cref="OpenToPlayersModel.Of"/> reads it.</para>
    /// <para>Expected outcome: True adds <see cref="OpenToPlayersModel.ThisComputerNote"/> before the firewall note and words the open status as this computer only; false leaves both as they are.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ThisComputerOnly { get; init; }

    /// <summary>The connection warning text, passed in as a string because this project cannot reference the host's.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the dialog show the host's warning about connections without this project depending on the host.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it to the host's <c>ConnectionWarning.Text</c>; <see cref="OpenToPlayersModel.Of"/> copies it to <see cref="OpenToPlayersView.Warning"/>.</para>
    /// <para>Expected outcome: The sentence to show unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Warning { get; init; }

    /// <summary>The sentence of a failure that is not a busy port, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the status line give the reason the lobby reported for a failed open or close.</para>
    /// <para>When to use: <c>OpenToPlayersDialog.Apply</c> sets it from the problem the lobby reports; <see cref="OpenToPlayersModel.Of"/> reads it only in <see cref="OpenToPlayersPhase.Failed"/>.</para>
    /// <para>Expected outcome: The sentence shown as the error status; null shows <see cref="OpenToPlayersModel.OpenFailed"/> instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? FailureText { get; init; }
}
