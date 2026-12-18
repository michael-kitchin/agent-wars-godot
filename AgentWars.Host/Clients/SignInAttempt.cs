namespace AgentWars.Host.Clients;

/// <summary>What a player brings to a sign-in.</summary>
/// <remarks>
/// <para>Purpose: Gathers the name, the password, the installed maps and the token of a rejoin, so the sign-in client takes one input.</para>
/// <para>When to use: By the join screen, the console's join mode and the tests.</para>
/// <para>Expected outcome: The password is used to make a proof and is not kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The name the player chose.</param>
/// <param name="Password">The password the player typed, or null.</param>
/// <param name="MapIds">The IDs of the installed maps.</param>
/// <param name="Rejoin">The token of a seat that the player held, or null for a new player.</param>
public sealed record SignInAttempt(string Name, string? Password, IReadOnlyList<string> MapIds, RejoinToken? Rejoin)
{
    /// <summary>Makes an attempt that has no password and no token.</summary>
    /// <remarks>
    /// <para>Purpose: The sign-in of a player at a host that asks for no password, and of the tests.</para>
    /// <para>When to use: When nothing else is known.</para>
    /// <para>Expected outcome: An attempt for a new player with no maps listed.</para>
    /// </remarks>
    /// <param name="name">The name the player chose.</param>
    public static SignInAttempt Plain(string name) => new(name, null, [], null);
}
