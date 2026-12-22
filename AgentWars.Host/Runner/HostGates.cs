using AgentWars.Core.Logging;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Makes the gate of a hosted match.</summary>
/// <remarks>
/// <para>Purpose: Builds the run's secrets, register and refusal log from the options, so every way to host a match uses the same gate. A host that listens beyond this computer with no password prints the warning of <see cref="ConnectionWarning"/>.</para>
/// <para>When to use: By the host mode, once for each run.</para>
/// <para>Expected outcome: A gate that asks for the password of the options, if any.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HostGates
{
    /// <summary>Makes the gate.</summary>
    /// <remarks>
    /// <para>Purpose: Stretches the password once for the run, which takes about a third of a second.</para>
    /// <para>When to use: Before the accept loop starts.</para>
    /// <para>Expected outcome: The gate.</para>
    /// </remarks>
    /// <param name="options">The parsed options.</param>
    /// <param name="mapId">The map of the match, which every player must have.</param>
    /// <param name="players">The register of the match's session, so that the gate signs players in to the register that holds their seats.</param>
    public static ConnectionGate Create(RunnerOptions options, string mapId, PlayerRegister players)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(players);
        if (options.Network.Listen == ListenScope.EveryNetwork && options.Network.Password is null)
        {
            GameLog.Info("Listening on every network with no password. {0}", ConnectionWarning.Text);
        }

        var secrets = new SignInSecrets(options.Network.Password);
        return new ConnectionGate(secrets, players, mapId, new RefusalLog(TimeProvider.System), TimeProvider.System);
    }
}
