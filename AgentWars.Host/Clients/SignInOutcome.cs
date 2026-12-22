namespace AgentWars.Host.Clients;

/// <summary>How a sign-in ended.</summary>
/// <remarks>
/// <para>Purpose: Tells the caller what to do next without reading a sentence.</para>
/// <para>When to use: In a <see cref="SignInResult"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SignInOutcome
{
    /// <summary>The host let the player in, and proved itself where it had to.</summary>
    SignedIn,

    /// <summary>The host refused the player.</summary>
    Refused,

    /// <summary>The host's proof is missing or wrong, so it may not be the host the player meant. No retry.</summary>
    WrongHost,

    /// <summary>The player typed a password and the host asks for none. Nothing was sent.</summary>
    PasswordNotUsed,

    /// <summary>The host is another run than the one that issued the token. Nothing was sent. The caller may join as a new player.</summary>
    OtherRun,

    /// <summary>What answered did not speak the sign-in.</summary>
    NotAHost,

    /// <summary>The host did not answer in time, or the connection was cut, before the sign-in was done. The caller may try again.</summary>
    NoAnswer,
}
