namespace AgentWars.Presentation.Network;

/// <summary>What the button of a recent game does.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen whether to sign in with a token or as a new player.</para>
/// <para>When to use: In a <see cref="RecentGameRow"/>.</para>
/// <para>Expected outcome: Rejoin when a token is held, otherwise Join.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RecentGameAction
{
    /// <summary>Sign in again with the token and go back to the seat.</summary>
    Rejoin,

    /// <summary>Sign in as a new player.</summary>
    Join,
}
