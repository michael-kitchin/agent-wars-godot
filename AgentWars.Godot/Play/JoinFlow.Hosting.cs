using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The hosting half of the join flow: a new lobby, or a saved match in a lobby.</summary>
/// <remarks>
/// <para>Purpose: Keeps the code that opens the host's lobby apart from the code that joins one, so neither file grows past its limit.</para>
/// <para>When to use: By the title screen's Host multiplayer, by <c>host=on</c>, and by the lobby's Load saved match.</para>
/// <para>Expected outcome: The hosted game is started on a worker, and the host player sits in the lobby when it is up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class JoinFlow
{
    /// <summary>Picks a saved match for the lobby, and asks who sits where.</summary>
    private HostLoadFlow? _loadFlow;

    /// <summary>Opens the lobby of a match that this player hosts.</summary>
    /// <remarks>
    /// <para>Purpose: Host multiplayer on the title screen. The host's own client sits in the lobby like a guest, with the host's controls on top. The door stays shut until the player opens it.</para>
    /// <para>When to use: When Host multiplayer is chosen, or <c>host=on</c> is given.</para>
    /// <para>Expected outcome: True when the lobby starts, and the lobby screen shows when the hosted game is up. False, with nothing done, while a lobby or a connection exists or the maps are still being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OpenHosted()
    {
        if (!CanOpenHosted())
        {
            return false;
        }

        StartHosting();
        _hosting.SeatAtFirst();
        _hosting.Begin(Packs, Maps(), Options().Matches, Commanders);
        return true;
    }

    /// <summary>Opens the lobby of a saved match that this player hosts, with no dialog.</summary>
    /// <remarks>
    /// <para>Purpose: <c>host=on</c> together with <c>load=</c> opens the file in a lobby at once, with the launch options' hand-overs and the host player at the first human seat.</para>
    /// <para>When to use: When the client starts with both options.</para>
    /// <para>Expected outcome: True when the lobby starts. False, with nothing done, while a lobby or a connection exists or the maps are still being read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The saved match.</param>
    /// <param name="toAi">The human seats that the AI takes.</param>
    /// <param name="toHuman">The AI seats that humans take.</param>
    public bool OpenHostedLoad(string file, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)
    {
        if (!CanOpenHosted())
        {
            return false;
        }

        StartHosting();
        int? host = null;
        try
        {
            AgentWars.Core.Storage.MatchFileHeader header = AgentWars.Core.Storage.MatchFileInspector.Inspect(file);
            LoadHandover defaults = LoadHandoverModel.Resolve(header, LoadHandoverModel.Defaults(LoadHandoverModel.Rows(header)));
            host = defaults.HostSeat;
        }
        catch (AgentWars.Core.Storage.MatchStorageException)
        {
            host = null;
        }

        _hosting.BeginLoaded(Packs, Maps(), Options().Matches, Commanders, file, new LoadHandover(toAi, toHuman, host));
        return true;
    }

    /// <summary>Tells whether a lobby may be opened now.</summary>
    /// <remarks>
    /// <para>Purpose: One lobby or connection at a time, and not before the maps are read.</para>
    /// <para>When to use: Before opening a lobby.</para>
    /// <para>Expected outcome: True when nothing is running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool CanOpenHosted() => !_hosting.IsStarting && _session is null && _connecting is null && !Maps().IsDefaultOrEmpty;

    /// <summary>Connects the lobby's parts and takes the host player's name.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by a new lobby and a saved match.</para>
    /// <para>When to use: Just before a hosted game is started.</para>
    /// <para>Expected outcome: The driver exists, the name is set and Load saved match is wired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StartHosting()
    {
        _hosting.Ensure(Lobby, _lobby, () => _session as HostingMatchSession, Commanders, ThisComputerOnly);
        if (_loadFlow is null)
        {
            _loadFlow = new HostLoadFlow(Maps);
            _loadFlow.Opened += ReplaceWithSaved;
            AddChild(_loadFlow);
            Lobby.AddChild(_loadFlow.Dialog);
            Lobby.LoadRequested += _loadFlow.Pick;
        }

        string cleaned = Nicknames.Normalize(Settings.Current.Nickname);
        _name = cleaned.Length > 0 ? cleaned : "Player";
    }

    /// <summary>Closes the lobby that is open and opens the saved match in a new one.</summary>
    /// <remarks>
    /// <para>Purpose: Load saved match in the host's lobby. The people who joined are told that the host left, and join again.</para>
    /// <para>When to use: When the host player opens the lobby in the load dialog.</para>
    /// <para>Expected outcome: The old hosted game is closed and the new one starts on a worker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The saved match.</param>
    /// <param name="handover">What the host player decided for each seat.</param>
    private void ReplaceWithSaved(string file, LoadHandover handover)
    {
        if (_hosting.IsStarting)
        {
            return;
        }

        CloseSession();
        DropConnection();
        _lobby.Reset();
        _hosting.Driver?.Reset();
        _hosting.BeginLoaded(Packs, Maps(), Options().Matches, Commanders, file, handover);
    }

    /// <summary>Takes the hosted game that a worker started.</summary>
    /// <remarks>
    /// <para>Purpose: Seats the host player at the seat that the lobby was opened for, under their own name. A failed start returns to the title.</para>
    /// <para>When to use: When the start's poll reports a result.</para>
    /// <para>Expected outcome: The session is the hosted one, and the lobby shows when its first state arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The hosted session.</param>
    private void FinishHosting(HostingMatchSession session)
    {
        _session = session;
        _starting = false;
        string name = _name;
        if (_hosting.HostSeat is { } seat)
        {
            JoinedLobby.Send(session, client => client.Lobby.TakeSeatAsync(seat));
        }

        JoinedLobby.Send(session, client => client.Lobby.RenameAsync(name));
    }
}
