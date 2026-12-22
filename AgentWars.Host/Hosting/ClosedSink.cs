using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Hosting;

/// <summary>The stage of a hosted game that takes no connection.</summary>
/// <remarks>
/// <para>Purpose: After the game closed, or after a match that closed its clients, a connection that still arrives must not wait for a stage that will never come.</para>
/// <para>When to use: Set as the target by the hosted game.</para>
/// <para>Expected outcome: The transport is disposed and the call counts as handled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ClosedSink : IClientSink
{
    /// <inheritdoc />
    public async Task AttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        await transport.DisposeAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryAttachAsync(ITransport<HostMessage, ClientMessage> transport, CancellationToken cancellationToken, bool local = false, string? playerId = null)
    {
        await AttachAsync(transport, cancellationToken, local, playerId).ConfigureAwait(false);
        return true;
    }
}
