using System.Globalization;
using AgentWars.Core.Network;

namespace AgentWars.Presentation.Network;

/// <summary>Works out the Open to players dialog.</summary>
/// <remarks>
/// <para>Purpose: Checks the port and the password, words the door's states and lists the addresses, so that the dialog holds no rule.</para>
/// <para>When to use: Each time a field or the door changes.</para>
/// <para>Expected outcome: An <see cref="OpenToPlayersView"/>. Only the button opens the door, and the password is never put in a text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpenToPlayersModel
{
    /// <summary>The label of the button that opens the door.</summary>
    public const string OpenLabel = "Open to players";

    /// <summary>The label of the button that closes it.</summary>
    public const string CloseLabel = "Stop letting players in";

    /// <summary>The note about the firewall and the router.</summary>
    public const string FirewallNote = "Your computer may ask whether Agent Wars may use the network. Allow it for private networks. Players outside your own network can join only if your router forwards this port to this computer.";

    /// <summary>The sentence before the door closes.</summary>
    public const string ClosingNote = "Nobody can join or come back until you open the door again. Players who are connected stay.";

    /// <summary>The note that this trial opens no other computer.</summary>
    public const string ThisComputerNote = "This game was started to listen on this computer only, so players on other computers cannot reach it.";

    /// <summary>Works out the view.</summary>
    /// <remarks>
    /// <para>Purpose: One place for every rule of the dialog.</para>
    /// <para>When to use: Whenever the dialog needs to draw.</para>
    /// <para>Expected outcome: The view for the given fields and door.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The fields and the door.</param>
    public static OpenToPlayersView Of(OpenToPlayersInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        bool portOk = int.TryParse(input.Port, NumberStyles.None, CultureInfo.InvariantCulture, out int port) && port is >= 1 and <= 65535;
        bool passwordOk = input.Password.Length <= JoinModel.MaxPassword;
        bool open = input.Phase == OpenToPlayersPhase.Open;
        bool closedForEdit = input.Phase is OpenToPlayersPhase.Closed or OpenToPlayersPhase.PortBusy or OpenToPlayersPhase.Failed;
        string? portProblem = input.Port.Length > 0 && !portOk
            ? string.Create(CultureInfo.InvariantCulture, $"A port is a number from 1 to 65535. The usual one is {HostAddress.DefaultPort}.")
            : null;
        string? passwordProblem = passwordOk ? null : string.Create(CultureInfo.InvariantCulture, $"A password has 1 to {JoinModel.MaxPassword} characters. This one is too long.");
        (string? status, bool error) = StatusOf(input, portOk ? port : 0);
        return new OpenToPlayersView
        {
            PortProblem = portProblem,
            PasswordProblem = passwordProblem,
            FirewallNote = input.ThisComputerOnly ? ThisComputerNote + " " + FirewallNote : FirewallNote,
            Warning = input.Warning,
            WarningStrong = input.Password.Length == 0,
            Addresses = open && portOk ? [.. input.Addresses.Select(address => new AddressLine(Join(address, port)))] : [],
            Status = status,
            StatusIsError = error,
            ButtonLabel = open ? CloseLabel : OpenLabel,
            CanPress = open || (closedForEdit && portOk && passwordOk),
            FieldsEditable = closedForEdit,
            ClosingNote = open ? ClosingNote : null,
        };
    }

    /// <summary>Says that a port is busy.</summary>
    /// <remarks>
    /// <para>Purpose: A busy port is a sentence for the player and not an error message.</para>
    /// <para>When to use: By <see cref="Of"/>, and by a test.</para>
    /// <para>Expected outcome: A sentence that names the port and what to do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="port">The port.</param>
    public static string PortBusy(int port) => string.Create(CultureInfo.InvariantCulture, $"Port {port} is already in use on this computer. Choose another port.");

    /// <summary>What the dialog says when the door could not be opened for a reason that is not a busy or refused port.</summary>
    /// <remarks>
    /// <para>Purpose: Every failure gets a sentence that points to the log, because nothing else on screen says what went wrong.</para>
    /// <para>When to use: When the host's attempt to open the door failed.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OpenFailed = "The door could not be opened. The log has the details.";

    /// <summary>What the dialog says when the door could not be closed.</summary>
    /// <remarks>
    /// <para>Purpose: A failed close is no longer silent.</para>
    /// <para>When to use: When the host's attempt to close the door failed.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CloseFailed = "The door could not be closed. The log has the details.";

    private static string Join(string address, int port) =>
        address.Contains(':', StringComparison.Ordinal) ? string.Create(CultureInfo.InvariantCulture, $"[{address}]:{port}") : string.Create(CultureInfo.InvariantCulture, $"{address}:{port}");

    private static (string? Text, bool Error) StatusOf(OpenToPlayersInput input, int port) => input.Phase switch
    {
        OpenToPlayersPhase.Opening => ("Opening…", false),
        OpenToPlayersPhase.Open => (input.ThisComputerOnly ? "Open on this computer only." : "Open. Players can join by the addresses below.", false),
        OpenToPlayersPhase.PortBusy => (PortBusy(port), true),
        OpenToPlayersPhase.Failed => (input.FailureText ?? OpenFailed, true),
        _ => ("Closed. Nobody can join or come back.", false),
    };
}
