namespace AgentWars.Presentation.Network;

/// <summary>Where the join screen is in connecting.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen lock its fields and show a Cancel button while a connection is made.</para>
/// <para>When to use: In a <see cref="JoinInput"/>.</para>
/// <para>Expected outcome: One value for each stage the connection reports.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum JoinPhase
{
    /// <summary>Nothing is under way. The fields can be edited.</summary>
    Editing,

    /// <summary>The connection and the encrypted handshake are under way.</summary>
    Connecting,

    /// <summary>The player is signing in.</summary>
    SigningIn,

    /// <summary>The connection was lost and is being made again.</summary>
    Reconnecting,
}
