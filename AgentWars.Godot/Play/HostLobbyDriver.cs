using System.Collections.Immutable;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Play;

/// <summary>Sends the host player's lobby changes and runs the door of a hosted lobby.</summary>
/// <remarks>
/// <para>Purpose: Joins the host's controls (<see cref="HostLobbyBar"/> and the host's parts of <see cref="NetworkLobbyScreen"/>) to the host's requests, and opens and closes the listener of the <see cref="AgentWars.Host.Hosting.HostedGame"/>. It decides nothing: the options step through <see cref="HostOptionCycle"/>, and the host refuses what the rules do not allow.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/>, and read each frame while a hosted lobby is up.</para>
/// <para>Expected outcome: A change goes to the host from the thread pool. A change that needs a yes asks first and then repeats itself with the yes. The door opens only from the dialog's button, and a busy port is a sentence in the dialog.</para>
/// <para>Exceptions: None thrown. A failed request is logged by its type.</para>
/// </remarks>
/// <param name="screen">The lobby screen.</param>
/// <param name="bar">The host's controls.</param>
/// <param name="session">Gives the hosted session, or null when none is up.</param>
/// <param name="maps">Gives the maps installed here.</param>
/// <param name="thisComputerOnly">Whether the launch option limits the door to this computer.</param>
internal sealed class HostLobbyDriver(NetworkLobbyScreen screen, HostLobbyBar bar, Func<HostingMatchSession?> session, Func<ImmutableArray<MapSummary>> maps, bool thisComputerOnly)
{
    /// <summary>The newest lobby the host's controls were drawn for.</summary>
    private LobbyInput? _input;

    /// <summary>The door request that is running, or null.</summary>
    private Task<DoorResult>? _door;

    /// <summary>What the dialog shows now.</summary>
    private DoorResult _state = new(OpenToPlayersPhase.Closed, [], null);

    /// <summary>The outcome of a door request.</summary>
    /// <param name="Phase">The door's phase after the request.</param>
    /// <param name="Addresses">The addresses to show while open.</param>
    /// <param name="Problem">The sentence of a refusal, or null.</param>
    private sealed record DoorResult(OpenToPlayersPhase Phase, IReadOnlyList<string> Addresses, string? Problem);

    /// <summary>Joins the controls to their handlers.</summary>
    /// <remarks>
    /// <para>Purpose: Subscribes to every event of the host's controls once.</para>
    /// <para>When to use: Once, after the screen is ready.</para>
    /// <para>Expected outcome: Each control reaches its request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lobby">The reader of the lobby, whose draws and questions this driver follows.</param>
    public void Connect(JoinedLobby lobby)
    {
        ArgumentNullException.ThrowIfNull(lobby);
        bar.Attach(screen);
        lobby.Shown += (view, input, mapId) =>
        {
            _input = input;
            bar.Update(view.Controls, maps(), mapId);
        };
        lobby.ConfirmationNeeded += sentence => screen.Confirm(sentence, () => Repeat?.Invoke());
        screen.SeatKindChosen += (seat, kind) => Change(confirmed => client => client.Lobby.SetSeatKindAsync(seat, Kind(kind), confirmed));
        screen.OptionPressed += key =>
        {
            if (_input is { } input)
            {
                LobbySettingsInput next = HostOptionCycle.Next(key, input.Settings);
                Change(_ => client => client.Lobby.SetOptionsAsync(Settings(next)));
            }
        };
        bar.MapPicked += id => Change(confirmed => client => client.Lobby.PickMapAsync(id, confirmed));
        bar.Dialog.OpenRequested += OpenDoor;
        bar.Dialog.CloseRequested += CloseDoor;
    }

    /// <summary>The change to send again once the player says yes.</summary>
    private Action? Repeat { get; set; }

    /// <summary>Forgets the door and the pending question, for a lobby that closed.</summary>
    /// <remarks>
    /// <para>Purpose: A new lobby starts with a shut door.</para>
    /// <para>When to use: When the lobby is left.</para>
    /// <para>Expected outcome: Nothing pending, and the dialog shows a shut door.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        _input = null;
        Repeat = null;
        _door = null;
        _state = new DoorResult(OpenToPlayersPhase.Closed, [], null);
        bar.Dialog.Apply(OpenToPlayersPhase.Closed, [], thisComputerOnly, null);
    }

    /// <summary>Shows the result of a door request when it is done.</summary>
    /// <remarks>
    /// <para>Purpose: The listener is opened on a worker and the dialog is only touched here, on the main thread.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The dialog follows the door.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Tick()
    {
        if (_door is { IsCompleted: true } done)
        {
            _door = null;
            _state = done.IsFaulted ? new DoorResult(OpenToPlayersPhase.Failed, [], "The door could not be opened.") : done.Result;
            bar.Dialog.Apply(_state.Phase, _state.Addresses, thisComputerOnly, _state.Problem);
        }
    }

    /// <summary>Sends a change to the host, and repeats it with the yes when the host asks for one.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the confirm-and-repeat rule of every lobby change.</para>
    /// <para>When to use: For a seat, an option or a map change.</para>
    /// <para>Expected outcome: The change goes out unconfirmed first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="make">Makes the request, given whether the player confirmed it.</param>
    private void Change(Func<bool, Func<SeatClient, Task>> make)
    {
        Repeat = () => JoinedLobby.Send(session(), make(true));
        JoinedLobby.Send(session(), make(false));
    }

    /// <summary>Opens the door from the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The only place that starts the listener. A launch option may limit it to this computer.</para>
    /// <para>When to use: When the dialog's button is pressed with a valid port.</para>
    /// <para>Expected outcome: A worker opens the door and <see cref="Tick"/> shows the result. A busy port is a sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="port">The port.</param>
    /// <param name="password">The password, or empty for none. It goes to the listener and nowhere else.</param>
    private void OpenDoor(int port, string password)
    {
        if (session() is not { } hosting || _door is not null)
        {
            return;
        }

        ListenScope scope = thisComputerOnly ? ListenScope.ThisComputer : ListenScope.EveryNetwork;
        bar.Dialog.Apply(OpenToPlayersPhase.Opening, [], thisComputerOnly, null);
        _door = Task.Run(async () =>
        {
            try
            {
                _ = await hosting.Game.OpenAsync(port, password.Length > 0 ? password : null, scope).ConfigureAwait(false);
                return new DoorResult(OpenToPlayersPhase.Open, Addresses(scope), null);
            }
            catch (Exception exception) when (exception is SocketException or IOException)
            {
                GameLog.Info("The door could not be opened ({0})", exception.GetType().Name);
                return new DoorResult(OpenToPlayersPhase.PortBusy, [], OpenToPlayersModel.PortBusy(port));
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
    private void CloseDoor()
    {
        if (session() is not { } hosting || _door is not null)
        {
            return;
        }

        _door = Task.Run(async () =>
        {
            await hosting.Game.CloseDoorAsync().ConfigureAwait(false);
            return new DoorResult(OpenToPlayersPhase.Closed, [], null);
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

    /// <summary>Converts the settings that the screen shows into the host's message.</summary>
    /// <remarks>
    /// <para>Purpose: A field-for-field copy, with no decision in it.</para>
    /// <para>When to use: When an option row is pressed.</para>
    /// <para>Expected outcome: The host's settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="set">The settings of the screen.</param>
    private static LobbySettings Settings(LobbySettingsInput set) =>
        new(set.TurnTimerMinutes, set.PlayerDrops, set.PauseOnDisconnect, set.KnockedOutSee, set.HumanBeatLimit, set.Battles)
        {
            KnockedOutMayMessage = set.KnockedOutMayMessage,
            RevealDirectMessages = set.RevealDirectMessages,
        };

    /// <summary>Converts a seat kind of the screen into the host's.</summary>
    /// <remarks>
    /// <para>Purpose: A field-for-field copy, with no decision in it.</para>
    /// <para>When to use: When a seat's kind button is pressed.</para>
    /// <para>Expected outcome: The matching kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of the screen.</param>
    private static LobbySeatKind Kind(LobbySeatKindInput kind) => kind switch
    {
        LobbySeatKindInput.Ai => LobbySeatKind.Ai,
        LobbySeatKindInput.Closed => LobbySeatKind.Closed,
        _ => LobbySeatKind.Human,
    };
}
