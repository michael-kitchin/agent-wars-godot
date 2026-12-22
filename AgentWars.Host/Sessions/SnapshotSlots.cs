using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Decides which outgoing messages share a place in a connection's queue.</summary>
/// <remarks>
/// <para>Purpose: Keeps the queue short when many requests of other clients make the host send snapshot after snapshot.</para>
/// <para>When to use: One for each connection, by <see cref="ClientConnection.Send"/>.</para>
/// <para>Expected outcome: At most one unsent snapshot of a kind waits, unless a snapshot of another kind or the start of a match came between, so the last snapshot that a client gets is always the newest.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SnapshotSlots
{
    /// <summary>The place of the last snapshot that was queued, with its kind.</summary>
    private (Type Kind, SnapshotSlot Slot)? _last;

    /// <summary>Guards <see cref="_last"/>, because the heartbeat sends from a task of its own.</summary>
    private readonly Lock _gate = new();

    /// <summary>Gives what to put into the queue for a message.</summary>
    /// <remarks>
    /// <para>Purpose: A snapshot takes the place of an unsent one of its kind.</para>
    /// <para>When to use: For every message, before it is queued.</para>
    /// <para>Expected outcome: The message itself, a new place for a snapshot, or null when the message is in the queue already.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message to send.</param>
    public HostMessage? Place(HostMessage message)
    {
        lock (_gate)
        {
            if (message is MatchStarting)
            {
                // A lobby state of a later lobby must not arrive before the start of this match.
                _last = null;
            }

            if (message is not (SeatViewUpdate or ObserverViewUpdate or LobbyStateUpdate))
            {
                return message;
            }

            if (_last is { } last && last.Kind == message.GetType() && last.Slot.TryReplace(message))
            {
                return null;
            }

            var slot = new SnapshotSlot(message);
            _last = (message.GetType(), slot);
            return slot;
        }
    }
}
