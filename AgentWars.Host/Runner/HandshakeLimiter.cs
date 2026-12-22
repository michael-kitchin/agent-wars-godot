using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Counts the handshakes that are running, in all and for each address.</summary>
/// <remarks>
/// <para>Purpose: A connection that has not finished its handshake costs the host a task and a socket. The limit for each address keeps one stranger who opens many silent connections from using up the places that everybody else needs.</para>
/// <para>When to use: One for each accept loop. <see cref="TryEnter"/> when a socket is accepted, and <see cref="Leave"/> when its handshake ends, however it ends.</para>
/// <para>Expected outcome: At most <see cref="SecureChannelSettings.MaxHandshakes"/> at once, and at most <see cref="SecureChannelSettings.MaxHandshakesPerAddress"/> from one address, where an address is an <see cref="AddressGroup"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HandshakeLimiter
{
    /// <summary>Guards the counts.</summary>
    private readonly object _gate = new();

    /// <summary>The running handshakes of each address key.</summary>
    private readonly Dictionary<string, int> _perAddress = new(StringComparer.Ordinal);

    /// <summary>The running handshakes in all.</summary>
    private int _total;

    /// <summary>The running handshakes in all.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test see that every handshake was counted out again.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: Zero when none runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Running
    {
        get
        {
            lock (_gate)
            {
                return _total;
            }
        }
    }

    /// <summary>Counts a handshake in, if both limits allow it.</summary>
    /// <remarks>
    /// <para>Purpose: Decides at once whether a new connection may start its handshake.</para>
    /// <para>When to use: Right after a socket is accepted.</para>
    /// <para>Expected outcome: True when counted, and then the caller must call <see cref="Leave"/>. False when a limit is reached, and the caller closes the socket.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The key of the peer's address, from <see cref="AddressGroup.KeyOf"/>.</param>
    public bool TryEnter(string address)
    {
        lock (_gate)
        {
            _perAddress.TryGetValue(address, out int mine);
            if (_total >= SecureChannelSettings.MaxHandshakes || mine >= SecureChannelSettings.MaxHandshakesPerAddress)
            {
                return false;
            }

            _perAddress[address] = mine + 1;
            _total++;
            return true;
        }
    }

    /// <summary>Counts a handshake out.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the place of a handshake that ended.</para>
    /// <para>When to use: Once for each successful <see cref="TryEnter"/>.</para>
    /// <para>Expected outcome: The counts fall, and an address with none left is forgotten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The key that was counted in.</param>
    public void Leave(string address)
    {
        lock (_gate)
        {
            if (!_perAddress.TryGetValue(address, out int mine))
            {
                return;
            }

            _total = Math.Max(0, _total - 1);
            if (mine <= 1)
            {
                _perAddress.Remove(address);
            }
            else
            {
                _perAddress[address] = mine - 1;
            }
        }
    }
}
