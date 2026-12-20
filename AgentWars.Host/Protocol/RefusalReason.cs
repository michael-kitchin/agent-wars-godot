namespace AgentWars.Host.Protocol;

/// <summary>Why a host refuses a client.</summary>
/// <remarks>
/// <para>Purpose: A stable name for each refusal, so the console and the client can show the same sentence.</para>
/// <para>When to use: In a <see cref="Refused"/> and in the count of refused connections.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RefusalReason
{
    /// <summary>The host has too many connections that have not signed in.</summary>
    TooManyConnections,

    /// <summary>The client has another version.</summary>
    OtherVersion,

    /// <summary>The password is wrong or missing.</summary>
    WrongPassword,

    /// <summary>The client typed a password, and the host needs none.</summary>
    NoPasswordNeeded,

    /// <summary>Too many wrong passwords came from one address lately.</summary>
    TooManyTries,

    /// <summary>The client lacks the host's map.</summary>
    MissingMap,

    /// <summary>The host has all the connections it allows.</summary>
    Full,

    /// <summary>Every seat is taken.</summary>
    EverySeatTaken,

    /// <summary>The seat of a returning player is no longer kept for them.</summary>
    SeatNotKept,

    /// <summary>The match is over.</summary>
    MatchOver,

    /// <summary>What answered is not an Agent Wars host, or the line was not a sign-in.</summary>
    NotAHost,

    /// <summary>The connection ended, or ran out of time, before it signed in. It says nothing about who it was.</summary>
    NoSignIn,
}
