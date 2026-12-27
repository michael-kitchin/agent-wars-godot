using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;

namespace AgentWars.Godot.Play;

/// <summary>What reading the updates of a joined session ended in.</summary>
/// <remarks>
/// <para>Purpose: Tells the flow whether to go on, to load the map, or to give up.</para>
/// <para>When to use: Returned by <see cref="JoinedLobby.Read"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum LobbyReading
{
    /// <summary>Nothing needs the flow: the lobby is up or the session has nothing new.</summary>
    Waiting,

    /// <summary>The match starts, or a running match sent its first view, and its map must load.</summary>
    MapNeeded,

    /// <summary>The connection ended for good.</summary>
    Ended,
}

/// <summary>The part of joining that reads the lobby's updates and draws the lobby.</summary>
/// <remarks>
/// <para>Purpose: Keeps the newest lobby state and the chat, shows them through <see cref="HostLobbyModel"/>, and keeps the updates that are not the lobby's so that the match screen can read them again. Nothing here connects, and nothing runs off the main thread.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/> and read each frame while a joined session is up.</para>
/// <para>Expected outcome: The lobby screen follows the host's lobby, and the preview shows its map when that map is installed here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="screen">The multiplayer lobby screen.</param>
/// <param name="preview">The map behind the lobby.</param>
/// <param name="maps">The maps that are installed here.</param>
internal sealed class JoinedLobby(NetworkLobbyScreen screen, LobbyPreview preview, Func<ImmutableArray<MapSummary>> maps)
{
    /// <summary>The most updates read in one frame, so that a long backlog never freezes a frame.</summary>
    private const int ReadsPerFrame = 64;

    /// <summary>The most updates kept for the match screen while the lobby is up.</summary>
    private const int MaxHeld = 512;

    /// <summary>The updates read while the lobby was up that the match screen needs again.</summary>
    private readonly List<ClientUpdate> _held = [];

    /// <summary>The chat lines of the lobby, newest last.</summary>
    private readonly List<LobbyChatLine> _chat = [];

    /// <summary>The newest lobby state, or null.</summary>
    private LobbyStateUpdate? _state;

    /// <summary>Whether the match that the lobby starts is a saved one, which every seat then opens on Command.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a match does not say whether it was loaded, and the lobby does.</para>
    /// <para>When to use: When the started match is handed to the client.</para>
    /// <para>Expected outcome: False with no lobby state, so a guest who rejoins a running match keeps the console folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ResumesSavedMatch => _state?.Loaded == true;

    /// <summary>Raised after the lobby is drawn, with what the host's own controls need.</summary>
    /// <remarks>
    /// <para>Purpose: The host's controls follow the lobby's flags and read its settings, without a second reader of the updates.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised after each draw with the view, the input it was made from and the ID of the lobby's map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HostLobbyView, LobbyInput, string>? Shown;

    /// <summary>Raised when the host asks the player to confirm a change before it is made.</summary>
    /// <remarks>
    /// <para>Purpose: Changing a seat that a player holds, or the map when seats would change, needs a yes first.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Raised with the host's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? ConfirmationNeeded;

    /// <summary>The ID of the map that the match needs.</summary>
    /// <remarks>
    /// <para>Purpose: Read after <see cref="Read"/> returned <see cref="LobbyReading.MapNeeded"/>.</para>
    /// <para>When to use: By the flow.</para>
    /// <para>Expected outcome: The host's map ID, or null before the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? MapId { get; private set; }

    /// <summary>Reads the updates that are waiting.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby is drawn from the newest state and the chat from its lines. The start, or the first view of a running match for a player who comes back, stops the reading.</para>
    /// <para>When to use: Each frame while the lobby is up.</para>
    /// <para>Expected outcome: At most a fixed number of updates are read. A reconnect that is under way shows as a notice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The joined session.</param>
    /// <param name="playerName">The name that was signed in with.</param>
    public LobbyReading Read(SeatRequestSession session, string playerName)
    {
        ArgumentNullException.ThrowIfNull(session);
        bool changed = false;
        for (int read = 0; read < ReadsPerFrame && session.TryRead(out ClientUpdate? update); read++)
        {
            switch (update)
            {
                case LobbyChanged lobby:
                    _state = lobby.State;
                    changed = true;
                    break;
                case LobbyChatArrived chat:
                    if (chat.IsRestart)
                    {
                        _chat.Clear();
                    }

                    _chat.AddRange(chat.Lines);
                    _chat.RemoveRange(0, Math.Max(0, _chat.Count - HostLobbyModel.MaxChatLines));
                    changed = true;
                    break;
                case RequestRefused { Reason: RejectionReason.NeedsConfirmation } needs:
                    ConfirmationNeeded?.Invoke(needs.Detail);
                    break;
                case RequestRefused refused:
                    screen.ShowNotice(refused.Detail);
                    break;
                case MatchStarted started:
                    return Start(started.MapId);
                case ViewArrived view:
                    _held.Add(view);
                    return Start(view.View.MapId);
                case MatchFinished finished:
                    _held.Add(finished);
                    return Start(finished.View.MapId);
                case ConnectionClosed:
                    return LobbyReading.Ended;
                default:
                    Keep(update!);
                    break;
            }
        }

        if (changed && _state is not null)
        {
            Show();
        }
        else if (session.Link is { Stage: RemoteStage.Reconnecting } link)
        {
            screen.ShowNotice(JoinModel.Of(new JoinInput { Name = playerName, Address = string.Empty, Password = string.Empty, Phase = JoinPhase.Reconnecting, Refusal = null, Attempt = link.Attempt, Warning = string.Empty }).Status);
        }

        return LobbyReading.Waiting;
    }

    /// <summary>Forgets the lobby and hides the map behind it.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving, or a connection that ended, must not leave a lobby of the last host on screen.</para>
    /// <para>When to use: By the flow when the player leaves or the connection ended.</para>
    /// <para>Expected outcome: No state, no chat, no held update, and the lobby and its preview are hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        _state = null;
        _held.Clear();
        _chat.Clear();
        MapId = null;
        preview.Close();
        screen.Visible = false;
    }

    /// <summary>Gives the kept updates back to the session.</summary>
    /// <remarks>
    /// <para>Purpose: The match screen must read what the lobby did not use, in the order that it came.</para>
    /// <para>When to use: When the map starts to load.</para>
    /// <para>Expected outcome: The session gives these updates first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session.</param>
    public void HandBack(SeatRequestSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.PushBack(_held);
        _held.Clear();
        preview.Close();
        screen.Visible = false;
    }

    /// <summary>Notes the map that the match needs and stops the reading.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the three ways a match begins.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: <see cref="MapId"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The host's map ID.</param>
    private LobbyReading Start(string mapId)
    {
        MapId = mapId;
        return LobbyReading.MapNeeded;
    }

    /// <summary>Keeps an update that is not the lobby's, within a bound.</summary>
    /// <remarks>
    /// <para>Purpose: A host that sends a great many updates in its lobby must not fill the client's memory.</para>
    /// <para>When to use: For each other update.</para>
    /// <para>Expected outcome: The update is kept until the bound is reached, and dropped after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    private void Keep(ClientUpdate update)
    {
        if (_held.Count < MaxHeld)
        {
            _held.Add(update);
        }
    }

    /// <summary>Draws the lobby from the newest state.</summary>
    /// <remarks>
    /// <para>Purpose: The model gives the rows, the options and every control's flag, and the map behind the lobby follows the homes.</para>
    /// <para>When to use: After a lobby state or a chat line.</para>
    /// <para>Expected outcome: The lobby shows, and the preview shows the map when it is installed here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Show()
    {
        LobbyStateUpdate state = _state!;
        ImmutableArray<MapSummary> installed = maps();
        MapSummary? map = installed.FirstOrDefault(candidate => string.Equals(candidate.Id, state.MapId, StringComparison.Ordinal));
        LobbyInput input = LobbyAdapter.Input(state, map, _chat);
        HostLobbyView view = HostLobbyModel.Of(input);
        screen.Visible = true;
        screen.Show(view, input, installed, map);
        Shown?.Invoke(view, input, state.MapId);
        if (LobbyPreviewRows.For(installed, state.MapId, input.Seats) is { } model)
        {
            preview.Use(model);
        }
        else
        {
            preview.Close();
        }
    }

    /// <summary>Sends a request to the host from the thread pool.</summary>
    /// <remarks>
    /// <para>Purpose: A lobby request never blocks a frame, and a failed one is logged by its type only.</para>
    /// <para>When to use: For each button of the lobby.</para>
    /// <para>Expected outcome: The request goes out, or nothing happens when there is no client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The session whose client sends.</param>
    /// <param name="send">The request.</param>
    public static void Send(SeatRequestSession? session, Func<SeatClient, Task> send)
    {
        if (session?.ActiveClient is not { } client)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await send(client).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Info("A lobby request did not go out ({0})", exception.GetType().Name);
            }
        });
    }
}
