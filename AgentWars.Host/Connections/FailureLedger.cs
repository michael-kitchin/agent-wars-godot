namespace AgentWars.Host.Connections;

/// <summary>Counts the wrong passwords and token proofs of each address.</summary>
/// <remarks>
/// <para>Purpose: After <see cref="SignInLimits.MaxFailures"/> failures from one address within <see cref="SignInLimits.FailureWindow"/>, passwords from it are refused for that long. At most <see cref="SignInLimits.MaxRememberedAddresses"/> addresses are remembered, the oldest dropped first, so a stranger who uses many addresses cannot make it grow.</para>
/// <para>When to use: One for each host. The gate records each failure and asks before it checks a password.</para>
/// <para>Expected outcome: A valid token is never asked about here, because several players can share an address.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock, so tests can move time by hand.</param>
public sealed class FailureLedger(TimeProvider time)
{
    /// <summary>Guards the entries.</summary>
    /// <remarks>
    /// <para>Purpose: Many connections ask at once.</para>
    /// <para>When to use: Around every read and write of <see cref="_entries"/>.</para>
    /// <para>Expected outcome: Never held while waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>The failures of each address, oldest address first.</summary>
    /// <remarks>
    /// <para>Purpose: The memory of the ledger.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: At most the limit of addresses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly LinkedList<(string Address, List<DateTimeOffset> Failures)> _entries = new();

    /// <summary>Tells whether passwords from an address are refused now.</summary>
    /// <remarks>
    /// <para>Purpose: Asked before a password is checked.</para>
    /// <para>When to use: By the gate, for a sign-in that has no valid token.</para>
    /// <para>Expected outcome: True when the address has had the most failures within the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The key of the address, from <see cref="AgentWars.Host.Transports.AddressGroup.KeyOf"/>.</param>
    public bool IsBlocked(string address)
    {
        lock (_gate)
        {
            DateTimeOffset now = time.GetUtcNow();
            for (LinkedListNode<(string Address, List<DateTimeOffset> Failures)>? node = _entries.First; node is not null; node = node.Next)
            {
                if (string.Equals(node.Value.Address, address, StringComparison.Ordinal))
                {
                    node.Value.Failures.RemoveAll(at => now - at >= SignInLimits.FailureWindow);
                    return node.Value.Failures.Count >= SignInLimits.MaxFailures;
                }
            }

            return false;
        }
    }

    /// <summary>Records a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Counts a wrong password or a wrong token proof against the address.</para>
    /// <para>When to use: By the gate, each time one is refused.</para>
    /// <para>Expected outcome: The address is the newest entry, and the oldest entry is dropped when the ledger is full.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The key of the address.</param>
    public void Record(string address)
    {
        lock (_gate)
        {
            DateTimeOffset now = time.GetUtcNow();
            List<DateTimeOffset>? failures = null;
            for (LinkedListNode<(string Address, List<DateTimeOffset> Failures)>? node = _entries.First; node is not null; node = node.Next)
            {
                if (string.Equals(node.Value.Address, address, StringComparison.Ordinal))
                {
                    failures = node.Value.Failures;
                    _entries.Remove(node);
                    break;
                }
            }

            failures ??= [];
            failures.RemoveAll(at => now - at >= SignInLimits.FailureWindow);
            failures.Add(now);
            _entries.AddLast((address, failures));
            while (_entries.Count > SignInLimits.MaxRememberedAddresses)
            {
                _entries.RemoveFirst();
            }
        }
    }

    /// <summary>The number of addresses remembered.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see the bound.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: At most the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int RememberedAddresses
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }
}
