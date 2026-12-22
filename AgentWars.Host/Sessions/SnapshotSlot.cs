using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>A place in a connection's outgoing queue that holds the newest of several whole snapshots.</summary>
/// <remarks>
/// <para>Purpose: A seat's view, an observer's view and the lobby's state each replace the one before, so a newer one takes the place of one that was not sent yet. Otherwise requests of one client would fill the queue of a slow other one, which would be cut off.</para>
/// <para>When to use: Only through <see cref="SnapshotSlots"/>. It derives from the message base so that it can wait in the same queue, and it is not a registered message kind, so it can never be serialized.</para>
/// <para>Expected outcome: The writer sends what <see cref="Take"/> gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record SnapshotSlot : HostMessage
{
    /// <summary>The newest snapshot, or null once the writer took it.</summary>
    private HostMessage? _newest;

    /// <summary>Makes a place for a snapshot.</summary>
    /// <param name="first">The snapshot that the place is made for.</param>
    public SnapshotSlot(HostMessage first) => _newest = first;

    /// <summary>Puts a newer snapshot in the place of one that was not sent.</summary>
    /// <remarks>
    /// <para>Purpose: The session's loop writes here while the writer may take the snapshot on its own task, so the change is atomic.</para>
    /// <para>When to use: For a snapshot of the same kind.</para>
    /// <para>Expected outcome: True when the writer will send the newer one. False when the old one was taken already, so the newer one needs a place of its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="newer">The newer snapshot.</param>
    public bool TryReplace(HostMessage newer)
    {
        while (Volatile.Read(ref _newest) is { } current)
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _newest, newer, current), current))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Takes the newest snapshot out of the place.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the writer what it sends.</para>
    /// <para>When to use: Once, when the writer reaches the place.</para>
    /// <para>Expected outcome: The snapshot. A second call gives null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostMessage? Take() => Interlocked.Exchange(ref _newest, null);
}
