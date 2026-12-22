using AgentWars.Host.Sessions;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>Points new connections at the stage of a hosted game that is current.</summary>
/// <remarks>
/// <para>Purpose: A connection that signed in while the stage changes waits for the next stage, and one that reaches a stage as it closes is handed on, so nobody is lost between the lobby, the match and the room after it.</para>
/// <para>When to use: One for each <see cref="HostedGame"/>. Call <see cref="Pend"/> before a change and <see cref="Route"/> when the next stage is ready.</para>
/// <para>Expected outcome: <see cref="TryAttachAsync"/> attaches a transport to the current stage, or to the next one when the current one has closed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class StageRoute
{
    /// <summary>Guards the target and its change signal.</summary>
    private readonly object _lock = new();

    /// <summary>The stage that takes new connections, or a task that completes when the next stage is ready.</summary>
    private Task<IClientSink> _target;

    /// <summary>The task behind <see cref="_target"/> while a change is under way.</summary>
    private TaskCompletionSource<IClientSink>? _pending;

    /// <summary>Completed whenever the target changes, so that a refused connection can look again.</summary>
    private TaskCompletionSource _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Makes a route with no stage yet, so that connections wait for the first one.</summary>
    public StageRoute()
    {
        _pending = new TaskCompletionSource<IClientSink>(TaskCreationOptions.RunContinuationsAsynchronously);
        _target = _pending.Task;
    }

    /// <summary>Gives a connection to the stage that is current.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for a stage that is being made, and tries the next one when a stage refuses because its queue closed.</para>
    /// <para>When to use: By the game's own attach.</para>
    /// <para>Expected outcome: True once a stage took the transport.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token was cancelled.</para>
    /// </remarks>
    /// <param name="transport">The host's end of the connection.</param>
    /// <param name="local">True for the host player's own client.</param>
    /// <param name="playerId">The register's ID of a player who signed in, or null.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, bool local, string? playerId, CancellationToken cancellationToken)
    {
        while (true)
        {
            Task<IClientSink> used;
            Task changed;
            lock (_lock)
            {
                used = _target;
                changed = _changed.Task;
            }

            IClientSink sink = await used.WaitAsync(cancellationToken).ConfigureAwait(false);
            if (await sink.TryAttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false))
            {
                return true;
            }

            // That stage closed its queue, so the next one has been announced or is about to be.
            await changed.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Makes new connections wait for the next stage.</summary>
    public void Pend()
    {
        lock (_lock)
        {
            _pending = new TaskCompletionSource<IClientSink>(TaskCreationOptions.RunContinuationsAsynchronously);
            SetTarget(_pending.Task);
        }
    }

    /// <summary>Sends new connections to a stage.</summary>
    /// <param name="sink">The stage.</param>
    public void Route(IClientSink sink)
    {
        lock (_lock)
        {
            _pending?.TrySetResult(sink);
            _pending = null;
            SetTarget(Task.FromResult(sink));
        }
    }

    /// <summary>Changes the target and wakes the connections that were refused by the old one.</summary>
    /// <param name="target">The new target.</param>
    private void SetTarget(Task<IClientSink> target)
    {
        _target = target;
        TaskCompletionSource old = _changed;
        _changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        old.TrySetResult();
    }
}
