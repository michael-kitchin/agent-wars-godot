using System.Collections.Immutable;
using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Play;

/// <summary>Sends the host player's lobby changes and runs the door of a hosted lobby.</summary>
/// <remarks>
/// <para>Purpose: Joins the host's controls (the host's parts of <see cref="NetworkLobbyScreen"/>) to the host's requests, and opens and closes the listener of the <see cref="AgentWars.Host.Hosting.HostedGame"/>. It decides nothing: the options are picked through <see cref="HostOptionCycle"/>, and the host refuses what the rules do not allow. The commander choices and keys stay on this computer in <see cref="HostSetupSnapshot"/>, and only the model of an AI seat goes to the lobby.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/>, and read each frame while a hosted lobby is up.</para>
/// <para>Expected outcome: A change goes to the host from the thread pool. A change that needs a yes asks first and then repeats itself with the yes. The door opens only from the dialog's button, and a busy port is a sentence in the dialog.</para>
/// <para>Exceptions: None thrown. A failed request is logged by its type.</para>
/// </remarks>
/// <param name="screen">The lobby screen.</param>
/// <param name="session">Gives the hosted session, or null when none is up.</param>
/// <param name="thisComputerOnly">Whether the launch option limits the door to this computer.</param>
internal sealed class HostLobbyDriver(NetworkLobbyScreen screen, Func<HostingMatchSession?> session, bool thisComputerOnly)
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
    private sealed record DoorResult(OpenToPlayersPhase Phase, IReadOnlyList<string> Addresses, string? Problem, int Port = 0);

    /// <summary>The host player's commander keys and model list.</summary>
    /// <remarks>
    /// <para>Purpose: The commander pop-over reads and writes them.</para>
    /// <para>When to use: Set when the driver is built.</para>
    /// <para>Expected outcome: Never null after construction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderDesk Desk { get; init; }

    /// <summary>The copy of the commander choices that the host's plan reads.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the host's threads off the pop-over's state.</para>
    /// <para>When to use: Set when the driver is built.</para>
    /// <para>Expected outcome: Updated after each commander change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostSetupSnapshot Setup { get; init; }

    /// <summary>Joins the screen's events to the host's requests.</summary>
    /// <remarks>
    /// <para>Purpose: Every control of the host player ends in one request, which the host checks again.</para>
    /// <para>When to use: Once, when the lobby is first shown.</para>
    /// <para>Expected outcome: The screen's host events send requests, and the door's dialog opens and closes the listener.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lobby">The reader of the lobby.</param>
    public void Connect(JoinedLobby lobby)
    {
        ArgumentNullException.ThrowIfNull(lobby);
        screen.Setup.Commanders.Keys = Desk.Keys;
        screen.Setup.Commanders.Models = Desk.List;
        lobby.Shown += (_, input, _) =>
        {
            _input = input;
            if (screen.Setup.Model is { } model)
            {
                Setup.Update(model, Desk.Keys);
            }
        };
        lobby.ConfirmationNeeded += sentence => screen.Confirm(sentence, () => Repeat?.Invoke());
        screen.SeatKindChosen += (seat, kind) => Change(confirmed => client => client.Lobby.SetSeatKindAsync(seat, Kind(kind), confirmed));
        screen.AddSeatRequested += seat => Change(confirmed => client => client.Lobby.SetSeatKindAsync(seat, LobbySeatKind.Human, confirmed));
        screen.OptionPicked += (key, index) => SendSettings(input => HostOptionCycle.Pick(key, input.Settings, index));
        screen.OptionToggled += key => SendSettings(input => HostOptionCycle.Next(key, input.Settings));
        screen.SetupChanged += options => SendSettings(input => input.Settings with { Setup = options });
        screen.MapPicked += id => Change(confirmed => client => client.Lobby.PickMapAsync(id, confirmed));
        screen.CommandersChanged += CommandersChanged;
        screen.Door.OpenRequested += OpenDoor;
        screen.Door.CloseRequested += CloseDoor;
    }

    /// <summary>The model that was last sent to the lobby for each seat, by seat number.</summary>
    private readonly Dictionary<int, (string Name, string? Model)> _sent = [];

    /// <summary>Sends the changed settings of the lobby to the host.</summary>
    /// <remarks>
    /// <para>Purpose: One path for the option drop-downs, the check boxes and the options panel.</para>
    /// <para>When to use: When the host player changes an option.</para>
    /// <para>Expected outcome: The host gets the whole settings. Nothing is sent before the first lobby state arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">Makes the new settings from the shown ones.</param>
    private void SendSettings(Func<LobbyInput, LobbySettingsInput> next)
    {
        if (_input is { } input)
        {
            LobbySettingsInput settings = next(input);
            Change(_ => client => client.Lobby.SetOptionsAsync(Settings(settings)));
        }
    }

    /// <summary>Keeps the copy of the commanders and sends the model of each AI seat to the lobby.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby shows who leads each AI side and what it costs, to everyone, and never receives a key. Keys stay in <see cref="Desk"/>.</para>
    /// <para>When to use: When the commander pop-over changes a choice.</para>
    /// <para>Expected outcome: The snapshot is updated, and a seat whose name or model changed sends one request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The shadow model.</param>
    private void CommandersChanged(LobbyModel model)
    {
        Setup.Update(model, Desk.Keys);
        int standIn = NetworkShadow.StandInRow(model);
        for (int row = 0; row < standIn; row++)
        {
            if (model.Rows[row].Kind != AgentWars.Core.Seats.SeatKind.Ai)
            {
                continue;
            }

            AgentWars.Presentation.Commanders.CommanderChoice choice = model.CommanderAt(row);
            int seat = row + 1;
            string? modelId = choice.HasModel ? choice.ModelId : null;
            (string, string?) now = (choice.Nickname, modelId);
            if (_sent.TryGetValue(seat, out (string Name, string? Model) before) && before == now)
            {
                continue;
            }

            _sent[seat] = now;
            JoinedLobby.Send(session(), client => client.Lobby.SetCommanderAsync(seat, choice.Nickname, modelId));
        }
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
        _sent.Clear();
        screen.Door.Apply(OpenToPlayersPhase.Closed, [], thisComputerOnly, null);
        screen.SetAddresses([]);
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
            screen.Door.Apply(_state.Phase, _state.Addresses, thisComputerOnly, _state.Problem);
            screen.SetAddresses(_state.Phase == OpenToPlayersPhase.Open ? [.. _state.Addresses.Select(address => $"{address}:{_state.Port}")] : []);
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
        screen.Door.Apply(OpenToPlayersPhase.Opening, [], thisComputerOnly, null);
        _door = Task.Run(async () =>
        {
            try
            {
                int opened = await hosting.Game.OpenAsync(port, password.Length > 0 ? password : null, scope).ConfigureAwait(false);
                return new DoorResult(OpenToPlayersPhase.Open, Addresses(scope), null, opened);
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
            Setup = set.Setup is { } setup ? LobbySetupMap.ToSetup(setup) : null,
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
