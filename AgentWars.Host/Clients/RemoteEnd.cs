namespace AgentWars.Host.Clients;

/// <summary>Why a connection to a host is over.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen choose between "back to the join screen", "try again" and "the host has gone".</para>
/// <para>When to use: Read from <see cref="RemoteState.End"/> when the stage is <see cref="RemoteStage.Ended"/>.</para>
/// <para>Expected outcome: Exactly one value, which says nothing about the host's address.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RemoteEnd
{
    /// <summary>The connection has not ended.</summary>
    None,

    /// <summary>The host refused the sign-in. The message says why.</summary>
    Refused,

    /// <summary>The host's certificate or proof was not the one expected. No proof was sent, or the host's proof was wrong.</summary>
    WrongHost,

    /// <summary>The host at the address is another run than the one that kept the seat.</summary>
    OtherRun,

    /// <summary>What answered did not speak the sign-in.</summary>
    NotAHost,

    /// <summary>The host did not answer in time, or the connection was cut, during the first sign-in.</summary>
    NoAnswer,

    /// <summary>A password was given to a host that uses none.</summary>
    PasswordNotUsed,

    /// <summary>Nothing answered at the address in time.</summary>
    Unreachable,

    /// <summary>The host said goodbye and gave a reason.</summary>
    Goodbye,

    /// <summary>The connection was lost and the player has no seat to come back to, so there is no token.</summary>
    LostWithoutSeat,

    /// <summary>Every attempt to come back failed. The player may try again by hand.</summary>
    GaveUp,

    /// <summary>This side closed the connection.</summary>
    Closed,
}
