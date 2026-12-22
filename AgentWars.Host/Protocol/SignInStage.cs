namespace AgentWars.Host.Protocol;

/// <summary>What a host is doing when a player signs in.</summary>
/// <remarks>
/// <para>Purpose: Tells the client which screen comes next.</para>
/// <para>When to use: In a <see cref="Welcome"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SignInStage
{
    /// <summary>The players gather before a match.</summary>
    Lobby,

    /// <summary>A match is running.</summary>
    Match,
}
