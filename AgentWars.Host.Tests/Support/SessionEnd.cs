namespace AgentWars.Host.Tests.Support;

/// <summary>Describes how a session's task stands, for the failure of a test whose connection was closed.</summary>
/// <remarks>
/// <para>Purpose: A connection that closes under a test can mean a fault in the host. This names the session's own exception, or says that it still runs.</para>
/// <para>When to use: Given to <see cref="TestClient.Explain"/> by a harness.</para>
/// <para>Expected outcome: One sentence with the type and message of the exception, which holds no secret in a test.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SessionEnd
{
    /// <summary>Describes a session task.</summary>
    /// <remarks>
    /// <para>Purpose: Shows whether the session failed, was cancelled, finished or still runs.</para>
    /// <para>When to use: In a callback, at the moment a test fails.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="running">The task of the session.</param>
    public static string Describe(Task running) => running.Status switch
    {
        TaskStatus.Faulted => $"The session failed: {running.Exception?.GetBaseException()}",
        TaskStatus.Canceled => "The session was cancelled.",
        TaskStatus.RanToCompletion => "The session had finished.",
        _ => "The session still runs, so the host closed this connection (a full queue or a drop) and the match did not fail.",
    };
}
