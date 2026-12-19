namespace AgentWars.Host.Clients;

/// <summary>Where a connection to a host stands.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen which banner to show: nothing, "connecting", "reconnecting, attempt n of 10" or the reason for the end.</para>
/// <para>When to use: Read from <see cref="RemoteState.Stage"/>.</para>
/// <para>Expected outcome: One value at a time. <see cref="Ended"/> is final unless the player retries by hand.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RemoteStage
{
    /// <summary>The first connection and sign-in are under way.</summary>
    Connecting,

    /// <summary>The connection is signed in and messages flow.</summary>
    SignedIn,

    /// <summary>The connection was lost and the client is trying to come back with its token.</summary>
    Reconnecting,

    /// <summary>The connection is over, for the reason in <see cref="RemoteState.End"/>.</summary>
    Ended,
}
