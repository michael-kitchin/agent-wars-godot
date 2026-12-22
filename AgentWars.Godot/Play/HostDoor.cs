using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Transports;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Play;

/// <summary>Runs the door of a hosted game from an Open to players dialog.</summary>
/// <remarks>
/// <para>Purpose: The one place that opens and closes the listener for the host player, in the lobby and in the match. The listener starts only from the dialog's button, a launch option may limit it to this computer, and a worker does the work so the main thread never waits.</para>
/// <para>When to use: Built once for each dialog by the lobby's driver and by the match's Players tab. <see cref="Tick"/> is called each frame.</para>
/// <para>Expected outcome: The dialog follows the door. A busy port is a sentence. The addresses that were opened are given to <paramref name="changed"/> with their port, and an empty list when the door shuts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="dialog">The dialog that asks for the port and the password.</param>
/// <param name="session">The hosted session, or null while none is up.</param>
/// <param name="thisComputerOnly">Whether the launch option limits the door to this computer.</param>
/// <param name="changed">Told of the addresses, each with its port, when the door has opened or closed.</param>
internal sealed class HostDoor(OpenToPlayersDialog dialog, Func<HostingMatchSession?> session, bool thisComputerOnly, Action<IReadOnlyList<string>> changed)
{
    /// <summary>The door request that is running, or null.</summary>
    private Task<DoorResult>? _door;

    /// <summary>The outcome of a door request.</summary>
    /// <param name="Phase">The door's phase after the request.</param>
    /// <param name="Addresses">The addresses to show while open.</param>
    /// <param name="Problem">The sentence of a refusal, or null.</param>
    /// <param name="Port">The port that opened.</param>
    private sealed record DoorResult(OpenToPlayersPhase Phase, IReadOnlyList<string> Addresses, string? Problem, int Port = 0);

    /// <summary>Whether a door request is running.</summary>
    public bool IsBusy => _door is not null;

    /// <summary>Connects the dialog's buttons.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog's two buttons are the only way to open or close the door.</para>
    /// <para>When to use: Once, after construction.</para>
    /// <para>Expected outcome: The dialog raises events that this class answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Connect()
    {
        dialog.OpenRequested += Open;
        dialog.CloseRequested += Close;
    }

    /// <summary>Shows the door as the hosted game has it, for a dialog that opens after the door did.</summary>
    /// <remarks>
    /// <para>Purpose: A match built after the lobby starts with the door that the lobby left.</para>
    /// <para>When to use: When the match's Players tab is built, and when the door's state changes.</para>
    /// <para>Expected outcome: The dialog shows an open door with its port, or a shut one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="open">Whether the listener is up.</param>
    /// <param name="port">Its port.</param>
    public void Show(bool open, int port, string? problem = null)
    {
        ListenScope scope = thisComputerOnly ? ListenScope.ThisComputer : ListenScope.EveryNetwork;
        IReadOnlyList<string> addresses = open ? Addresses(scope) : [];
        OpenToPlayersPhase phase = open ? OpenToPlayersPhase.Open : problem is null ? OpenToPlayersPhase.Closed : OpenToPlayersPhase.Failed;
        dialog.Apply(phase, addresses, thisComputerOnly, problem);
        changed(open ? [.. addresses.Select(address => $"{address}:{port}")] : []);
    }

    /// <summary>Forgets the door, for a lobby that closed.</summary>
    /// <remarks>
    /// <para>Purpose: A new lobby starts with a shut door.</para>
    /// <para>When to use: When the lobby is left.</para>
    /// <para>Expected outcome: The dialog shows a shut door and no address is listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        _door = null;
        dialog.Apply(OpenToPlayersPhase.Closed, [], thisComputerOnly, null);
        changed([]);
    }

    /// <summary>Shows the result of a door request when it is done.</summary>
    /// <remarks>
    /// <para>Purpose: The dialog is only touched here, on the main thread.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The dialog follows the door.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Tick()
    {
        if (_door is not { IsCompleted: true } done)
        {
            return;
        }

        _door = null;
        DoorResult state = done.IsFaulted ? new DoorResult(OpenToPlayersPhase.Failed, [], OpenToPlayersModel.OpenFailed) : done.Result;
        dialog.Apply(state.Phase, state.Addresses, thisComputerOnly, state.Problem);
        changed(state.Phase == OpenToPlayersPhase.Open ? [.. state.Addresses.Select(address => $"{address}:{state.Port}")] : []);
    }

    /// <summary>Opens the door from the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The only place that starts the listener.</para>
    /// <para>When to use: When the dialog's button is pressed with a valid port.</para>
    /// <para>Expected outcome: A worker opens the door and <see cref="Tick"/> shows the result. A busy port is a sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="port">The port.</param>
    /// <param name="password">The password, or empty for none. It goes to the listener and nowhere else.</param>
    private void Open(int port, string password)
    {
        if (session() is not { } hosting || _door is not null)
        {
            return;
        }

        ListenScope scope = thisComputerOnly ? ListenScope.ThisComputer : ListenScope.EveryNetwork;
        dialog.Apply(OpenToPlayersPhase.Opening, [], thisComputerOnly, null);
        _door = Task.Run(async () =>
        {
            try
            {
                int opened = await hosting.Game.OpenAsync(port, password.Length > 0 ? password : null, scope).ConfigureAwait(false);
                return new DoorResult(OpenToPlayersPhase.Open, Addresses(scope), null, opened);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Only the error code or the type is logged, because the text of a socket exception can quote an address.
                GameLog.Error("The door could not be opened ({0})", exception is SocketException socket ? socket.SocketErrorCode : exception.GetType().Name);
                return exception switch
                {
                    SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse } => new DoorResult(OpenToPlayersPhase.PortBusy, [], OpenToPlayersModel.PortBusy(port)),
                    SocketException { SocketErrorCode: SocketError.AccessDenied } => new DoorResult(OpenToPlayersPhase.Failed, [], ListenTexts.For(SocketError.AccessDenied, port)),
                    _ => new DoorResult(OpenToPlayersPhase.Failed, [], OpenToPlayersModel.OpenFailed),
                };
            }
        });
    }

    /// <summary>Closes the door from the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Stops letting players in. Connected players stay.</para>
    /// <para>When to use: When the dialog's button is pressed while the door is open.</para>
    /// <para>Expected outcome: A worker closes the listener, and the dialog shows a shut door.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Close()
    {
        if (session() is not { } hosting || _door is not null)
        {
            return;
        }

        _door = Task.Run(async () =>
        {
            try
            {
                await hosting.Game.CloseDoorAsync().ConfigureAwait(false);
                return new DoorResult(OpenToPlayersPhase.Closed, [], null);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Error("The door could not be closed ({0})", exception.GetType().Name);
                return new DoorResult(OpenToPlayersPhase.Failed, [], OpenToPlayersModel.CloseFailed);
            }
        });
    }

    /// <summary>Lists the addresses that other players can use.</summary>
    /// <remarks>
    /// <para>Purpose: A door limited to this computer has one address, and an open one lists the addresses of this computer.</para>
    /// <para>When to use: When the door has opened.</para>
    /// <para>Expected outcome: Text addresses, in the order <see cref="OwnAddresses"/> gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scope">What the door listens on.</param>
    private static string[] Addresses(ListenScope scope) =>
        scope == ListenScope.ThisComputer ? [System.Net.IPAddress.Loopback.ToString()] : [.. OwnAddresses.Read().Select(address => address.ToString())];
}
