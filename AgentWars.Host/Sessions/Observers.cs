using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>Holds the clients that observe the match.</summary>
/// <remarks>
/// <para>Purpose: Keeps what each observer looks at and the last turn it asked to resolve. It decides nothing about seats: the session says who may observe and when a view falls back.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread.</para>
/// <para>Expected outcome: Observers are kept in the order they joined.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class Observers
{
    /// <summary>The observers in the order they joined, with what each looks at and asked for.</summary>
    /// <remarks>
    /// <para>Purpose: The state of every observer.</para>
    /// <para>When to use: By the methods of this class.</para>
    /// <para>Expected outcome: One entry for each observing client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Entry> _entries = [];

    /// <summary>The number of observers.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether anybody watches.</para>
    /// <para>When to use: When deciding whether a turn may resolve.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => _entries.Count;

    /// <summary>Lists the observing clients with the seat each watches as.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the session send each observer its view.</para>
    /// <para>When to use: When sending views, playbacks and the end.</para>
    /// <para>Expected outcome: A snapshot in joining order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<(ClientConnection Client, SeatId? ViewAs)> Watching => [.. _entries.Select(entry => (entry.Client, entry.ViewAs))];

    /// <summary>Tells whether a client observes.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's requests are not a seat's requests.</para>
    /// <para>When to use: Before a request is routed.</para>
    /// <para>Expected outcome: True for an observing client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public bool Contains(ClientConnection client) => _entries.Any(entry => ReferenceEquals(entry.Client, client));

    /// <summary>Starts or changes an observer's view.</summary>
    /// <remarks>
    /// <para>Purpose: A second request changes the view at once and keeps what the observer asked for this turn.</para>
    /// <para>When to use: After the session has accepted an observe request.</para>
    /// <para>Expected outcome: The client observes the given view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="viewAs">The seat to watch as, or null for every side.</param>
    public void Observe(ClientConnection client, SeatId? viewAs)
    {
        GameLog.Debug("A client observes as {0}", viewAs?.ToString() ?? "every side");
        int index = _entries.FindIndex(entry => ReferenceEquals(entry.Client, client));
        if (index < 0)
        {
            _entries.Add(new Entry(client, viewAs, null));
        }
        else
        {
            _entries[index] = _entries[index] with { ViewAs = viewAs };
        }
    }

    /// <summary>Removes a client from the observers.</summary>
    /// <remarks>
    /// <para>Purpose: A dropped client no longer holds a waiting match back, or sets it running.</para>
    /// <para>When to use: When a client drops.</para>
    /// <para>Expected outcome: The client is gone. A client that did not observe is ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public void Remove(ClientConnection client) => _entries.RemoveAll(entry => ReferenceEquals(entry.Client, client));

    /// <summary>Records that an observer asked for a turn to resolve, or took it back.</summary>
    /// <remarks>
    /// <para>Purpose: An observer asks with a Ready and takes it back with an un-Ready.</para>
    /// <para>When to use: On those requests from an observing client.</para>
    /// <para>Expected outcome: The turn is stored, or cleared when it is the one stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="asking">True for an ask and false for a withdrawal.</param>
    public void Ask(ClientConnection client, int turn, bool asking)
    {
        int index = _entries.FindIndex(entry => ReferenceEquals(entry.Client, client));
        if (index < 0)
        {
            return;
        }

        Entry entry = _entries[index];
        if (asking)
        {
            _entries[index] = entry with { AskedTurn = turn };
        }
        else if (entry.AskedTurn == turn)
        {
            _entries[index] = entry with { AskedTurn = null };
        }
    }

    /// <summary>Tells whether every observer asked for a turn to resolve.</summary>
    /// <remarks>
    /// <para>Purpose: With no human playing, a turn resolves only after every observer has asked.</para>
    /// <para>When to use: When deciding whether a turn may resolve.</para>
    /// <para>Expected outcome: True when every observer that counts asked for that turn. It is true with no observers, and when none of them counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="counts">Tells whether an observer's request is needed, or null when every observer's is.</param>
    public bool AllAskedFor(int turn, Func<ClientConnection, bool>? counts = null) => _entries.Where(entry => counts?.Invoke(entry.Client) ?? true).All(entry => entry.AskedTurn == turn);

    /// <summary>Hands an observer's place to the new connection of the same player.</summary>
    /// <remarks>
    /// <para>Purpose: A returning player who was watching keeps what they watch as and what they asked for this turn.</para>
    /// <para>When to use: When a seat changes hands to a new connection.</para>
    /// <para>Expected outcome: The new connection takes the old one's entry. Nothing changes when the old one did not observe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="previous">The old connection.</param>
    /// <param name="fresh">The new connection.</param>
    public void Replace(ClientConnection previous, ClientConnection fresh)
    {
        int index = _entries.FindIndex(entry => ReferenceEquals(entry.Client, previous));
        if (index >= 0)
        {
            _entries[index] = _entries[index] with { Client = fresh };
        }
    }

    /// <summary>Sends observers of a seat that is out back to every side.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is knocked out has no view to watch as. This is called before the turn's playback and view are sent, so both are those of every side.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: Each observer of a seat that is not playing watches every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isPlaying">Tells whether a seat is still in the match.</param>
    public void DropOutSeats(Func<SeatId, bool> isPlaying)
    {
        for (int index = 0; index < _entries.Count; index++)
        {
            if (_entries[index].ViewAs is { } seat && !isPlaying(seat))
            {
                GameLog.Info("An observer of {0} goes back to every side", seat);
                _entries[index] = _entries[index] with { ViewAs = null };
            }
        }
    }

    /// <summary>One observer.</summary>
    /// <remarks>
    /// <para>Purpose: A client, what it watches and the turn it asked for.</para>
    /// <para>When to use: Inside this class only.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Client">The client.</param>
    /// <param name="ViewAs">The seat watched as, or null for every side.</param>
    /// <param name="AskedTurn">The turn that it asked to resolve, or null.</param>
    private sealed record Entry(ClientConnection Client, SeatId? ViewAs, int? AskedTurn);
}
