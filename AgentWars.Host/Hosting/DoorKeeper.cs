using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>Remembers the door's last opening and answers the lobby's requests to open and close it.</summary>
/// <remarks>
/// <para>Purpose: Takes the door's own bookkeeping out of the hosted game: the port, password and scope of the last opening, which a request from the lobby to open the door again reuses, and the sentence that says why the door closed by itself.</para>
/// <para>When to use: One for each hosted game, made with its door. The hosted game sets <see cref="HostedDoor.Changed"/> to <see cref="DoorChanged"/>.</para>
/// <para>Expected outcome: A request that fails is logged and does not escape, and the lobby that is current is told in one sentence. The lobby also hears of every change of the door.</para>
/// <para>Exceptions: None from the request handlers.</para>
/// </remarks>
/// <param name="door">The door.</param>
/// <param name="lobby">Gives the lobby that is current, or null when there is none.</param>
internal sealed class DoorKeeper(HostedDoor door, Func<LobbySession?> lobby)
{
    /// <summary>The port and password of the last opening, for a request from the lobby to open the door again.</summary>
    private (int Port, string? Password, ListenScope Scope)? _lastOpening;

    /// <summary>Called with true when the door opens and with false when it closes.</summary>
    public Action<bool>? Changed { get; set; }

    /// <summary>The sentence that says why the door closed when the listener broke, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Opens the door and remembers the opening.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the opening for a later request from the lobby.</para>
    /// <para>When to use: In place of opening the door directly.</para>
    /// <para>Expected outcome: The port that the door holds.</para>
    /// <para>Exceptions: <see cref="System.Net.Sockets.SocketException"/> when the port is busy.</para>
    /// </remarks>
    /// <param name="port">The port, or 0 for a free one.</param>
    /// <param name="password">The password, or null for none.</param>
    /// <param name="scope">Whether to listen on this computer only or on every network.</param>
    public async Task<int> OpenAsync(int port, string? password, ListenScope scope)
    {
        int opened = await door.OpenAsync(port, password, scope).ConfigureAwait(false);
        _lastOpening = (port, password, scope);
        return opened;
    }

    /// <summary>Answers the host player's request to open or close the door.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby's switch for the door. A failure is logged, and the lobby that is current is told.</para>
    /// <para>When to use: When the lobby asks to open or close the door.</para>
    /// <para>Expected outcome: The door is in the state asked for, or the failure is logged and the lobby is told that the door could not be changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="open">True to open.</param>
    public async Task AnswerOpenRequestAsync(bool open)
    {
        try
        {
            if (!open)
            {
                await door.CloseAsync().ConfigureAwait(false);
            }
            else if (_lastOpening is { } last && !door.IsOpen)
            {
                await OpenAsync(last.Port, last.Password, last.Scope).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Only the error code or the type is logged, because the text of a socket exception can quote an address.
            GameLog.Error("The door could not be changed ({0})", exception is SocketException socket ? socket.SocketErrorCode : exception.GetType().Name);
            lobby()?.Tell(new RequestRejected(RejectionReason.LobbyRefused, FaultTexts.Door));
        }
    }

    /// <summary>Follows the door in the lobby and tells the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the problem sentence and the lobby's view of the door current.</para>
    /// <para>When to use: Set as the door's change handler.</para>
    /// <para>Expected outcome: The lobby shows the door as open or closed, and <see cref="Changed"/> is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="open">Whether the door is open.</param>
    /// <param name="broke">Whether a listener that failed closed it.</param>
    public void DoorChanged(bool open, bool broke)
    {
        Problem = broke ? "The door to other computers closed because the listener failed. Open it again to let players in." : null;
        lobby()?.SetHostOpen(open);
        Changed?.Invoke(open);
    }
}
