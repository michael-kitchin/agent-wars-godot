namespace AgentWars.Host.Connections;

/// <summary>The fixed numbers of the gate.</summary>
/// <remarks>
/// <para>Purpose: Keeps every limit of an unsigned connection and of the sign-in in one place, so a reviewer can read them together.</para>
/// <para>When to use: By the gate, the accept loop and the tests.</para>
/// <para>Expected outcome: The numbers of the plan for several humans.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SignInLimits
{
    /// <summary>The longest line of a connection that has not signed in, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: A stranger cannot make the host buffer more than this before it has proved anything.</para>
    /// <para>When to use: When a transport is made for the host side of a connection.</para>
    /// <para>Expected outcome: 4 KiB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int UnsignedLineBytes = 4096;

    /// <summary>The most players that are connected at once.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves room for six players and a few reconnects. A valid token is let in beyond it.</para>
    /// <para>When to use: By the gate for a new player.</para>
    /// <para>Expected outcome: Twelve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxSignedIn = 12;

    /// <summary>The most map IDs that a sign-in may list.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds what the host reads from a stranger.</para>
    /// <para>When to use: By the gate.</para>
    /// <para>Expected outcome: Sixty-four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxMapIds = 64;

    /// <summary>The most wrong passwords from one address within <see cref="FailureWindow"/> before it is blocked.</summary>
    /// <remarks>
    /// <para>Purpose: Makes guessing slow even over many connections.</para>
    /// <para>When to use: By <see cref="FailureLedger"/>.</para>
    /// <para>Expected outcome: Five.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxFailures = 5;

    /// <summary>The most addresses that the ledger of failures remembers.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the ledger from growing without bound. The oldest are dropped first.</para>
    /// <para>When to use: By <see cref="FailureLedger"/>.</para>
    /// <para>Expected outcome: 256.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxRememberedAddresses = 256;

    /// <summary>How long the answer to a wrong password waits.</summary>
    /// <remarks>
    /// <para>Purpose: Slows each guess down.</para>
    /// <para>When to use: By the gate before it refuses a wrong password or token proof.</para>
    /// <para>Expected outcome: One second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan WrongPasswordDelay = TimeSpan.FromSeconds(1);

    /// <summary>The time in which failures are counted, and the time that an address stays blocked.</summary>
    /// <remarks>
    /// <para>Purpose: Five failures within a minute block passwords from the address for a minute.</para>
    /// <para>When to use: By <see cref="FailureLedger"/>.</para>
    /// <para>Expected outcome: One minute.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(1);

    /// <summary>The longest that sending a refusal may take.</summary>
    /// <remarks>
    /// <para>Purpose: A client that does not read cannot hold a connection open by being refused.</para>
    /// <para>When to use: By the gate when it refuses.</para>
    /// <para>Expected outcome: Two seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan RefusalSendLimit = TimeSpan.FromSeconds(2);

    /// <summary>The time between two lines of the log of refused connections for one reason.</summary>
    /// <remarks>
    /// <para>Purpose: A stranger cannot fill the log.</para>
    /// <para>When to use: By <see cref="RefusalLog"/>.</para>
    /// <para>Expected outcome: One minute.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan RefusalLogInterval = TimeSpan.FromMinutes(1);
}
