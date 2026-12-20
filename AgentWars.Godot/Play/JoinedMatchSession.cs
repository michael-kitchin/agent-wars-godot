using AgentWars.Core.Logging;
using AgentWars.Host.Clients;

namespace AgentWars.Godot.Play;

/// <summary>A match that another computer hosts and this player joined.</summary>
/// <remarks>
/// <para>Purpose: Plays a match through a <see cref="RemoteConnection"/>, which signs in and comes back by itself when the connection is lost. A guest has no commander controls: the Commanders tab shows read-only cards from the host's status messages.</para>
/// <para>When to use: By the join screen, once the connection has signed in and the host has started the match.</para>
/// <para>Expected outcome: Updates are read from the main thread only and in the order that the connections made them. A lost connection is a <see cref="Link"/> state that the screen can show. The update <see cref="ConnectionClosed"/> comes only when the connection has ended for good: after the last attempt or a goodbye.</para>
/// <para>Exceptions: None from the members.</para>
/// </remarks>
/// <param name="connection">The signed-in connection, which this session closes.</param>
internal sealed class JoinedMatchSession(RemoteConnection connection) : SeatRequestSession
{
    /// <summary>The longest that the guest's goodbye may take before the connection is cut.</summary>
    private static readonly TimeSpan LeaveWait = TimeSpan.FromSeconds(2);

    /// <summary>Whether the end of the connection has been given as an update.</summary>
    private bool _endReported;

    /// <summary>The connection that this session plays through, so that the join screens can send their lobby requests.</summary>
    public RemoteConnection Connection => connection;

    /// <inheritdoc />
    public override ICommanderControls? Commanders => null;

    /// <inheritdoc />
    public override RemoteState? Link => connection.State;

    /// <inheritdoc />
    protected override SeatClient? Client => connection.Client;

    /// <inheritdoc />
    public override bool TryRead(out ClientUpdate? update)
    {
        if (TryReadHeld(out update))
        {
            return true;
        }

        if (connection.TryRead(out update))
        {
            return true;
        }

        // The end of a connection that will be mended is not an update. Only an end for good is, and only once everything before it was read.
        if (connection.State.Stage != RemoteStage.Ended)
        {
            _endReported = false;
            return false;
        }

        if (_endReported)
        {
            return false;
        }

        _endReported = true;
        update = new ConnectionClosed();
        return true;
    }

    /// <inheritdoc />
    protected override async Task CloseAsync()
    {
        // The guest says that it leaves, so the host keeps the seat at once and does not wait for a heartbeat to fail.
        if (connection.Client is { } client && connection.State.Stage == RemoteStage.SignedIn)
        {
            try
            {
                await client.LeaveAsync().WaitAsync(LeaveWait).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Info("The goodbye to the host did not go out ({0})", exception.GetType().Name);
            }
        }

        await connection.DisposeAsync().ConfigureAwait(false);
    }
}
