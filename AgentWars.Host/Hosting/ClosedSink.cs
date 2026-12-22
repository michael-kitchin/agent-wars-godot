using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>The stage of a hosted game that takes no connection.</summary>
/// <remarks>
/// <para>Purpose: After the game closed, or after a match that closed its clients, a connection that still arrives must not wait for a stage that will never come, and reads why the game ended.</para>
/// <para>When to use: Set as the target by the hosted game, with the reason that the game's own goodbye gives.</para>
/// <para>Expected outcome: The transport is sent the goodbye with that reason and disposed, and the call counts as handled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="reason">Why the game ended.</param>
internal sealed class ClosedSink(GoodbyeReason reason) : IClientSink
{
    /// <inheritdoc />
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        await LateGoodbye.SayAsync(transport, reason).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        await AttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false);
        return true;
    }
}
