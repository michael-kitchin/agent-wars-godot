using System.Security.Cryptography;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Connections;

/// <summary>Knows the players of one run of the host.</summary>
/// <remarks>
/// <para>Purpose: Holds each player's ID, name, token and the order in which they signed in, and whether each is connected or away. The token is kept itself and not a hash, because it is the key of the proof that lets its player rejoin. Everything is in memory and ends with the run.</para>
/// <para>When to use: One for each run of a host. The gate and the sessions' loops both use it, so it guards its state with a lock and never waits for anything inside it.</para>
/// <para>Expected outcome: A player without a token is forgotten when their connection ends, so a stranger who signs in again and again cannot make it grow.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlayerRegister
{
    /// <summary>Guards every field.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the gate and a session's loop share the register.</para>
    /// <para>When to use: Around every read and write of the fields below, for no longer than a lookup.</para>
    /// <para>Expected outcome: Never held while waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>The players, by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a player.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: Compared by ordinal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, Entry> _players = new(StringComparer.Ordinal);

    /// <summary>The order number of the next player.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers who signed in first.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: Rises by one for each new player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _nextOrder = 1;

    /// <summary>The number of the next connection.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a new connection of a player from an old one.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: Rises by one for each connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private long _nextConnection = 1;

    /// <summary>How many players are connected.</summary>
    /// <remarks>
    /// <para>Purpose: The count that the limit of signed-in connections reads.</para>
    /// <para>When to use: Read at any time.</para>
    /// <para>Expected outcome: The number of players with a connection now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ConnectedCount
    {
        get
        {
            lock (_gate)
            {
                return _players.Values.Count(player => player.ConnectionId is not null);
            }
        }
    }

    /// <summary>Adds a new player who is connected, unless too many are.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the limit and adds in one step, so two sign-ins at once cannot both take the last place.</para>
    /// <para>When to use: By the gate for a player who has no token.</para>
    /// <para>Expected outcome: The new connection, or null when <paramref name="maxConnected"/> players are connected already.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The player's cleaned name.</param>
    /// <param name="maxConnected">The most connected players that are allowed.</param>
    /// <param name="maps">The IDs of the maps that the player has, or null when not known.</param>
    public PlayerConnection? TryAdd(string name, int maxConnected, IReadOnlyList<string>? maps = null)
    {
        lock (_gate)
        {
            if (_players.Values.Count(player => player.ConnectionId is not null) >= maxConnected)
            {
                return null;
            }

            string id = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            long connection = _nextConnection++;
            _players[id] = new Entry(id, name, _nextOrder++) { ConnectionId = connection, Maps = maps ?? [] };
            return new PlayerConnection(id, connection);
        }
    }

    /// <summary>Changes the name that a player is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: A player may change their name in the lobby.</para>
    /// <para>When to use: By the lobby, with a name that was cleaned.</para>
    /// <para>Expected outcome: The player has the new name. An unknown player changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    /// <param name="name">The cleaned name.</param>
    public void Rename(string playerId, string name)
    {
        lock (_gate)
        {
            if (_players.TryGetValue(playerId, out Entry? player))
            {
                player.Name = name;
            }
        }
    }

    /// <summary>Tells whether a player has a map installed.</summary>
    /// <remarks>
    /// <para>Purpose: A change of map must not leave out a player who cannot load it.</para>
    /// <para>When to use: By the lobby, before it changes the map.</para>
    /// <para>Expected outcome: True when the player named the map at sign-in, or when nothing is known about the player's maps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    /// <param name="mapId">The map.</param>
    public bool HasMap(string playerId, string mapId)
    {
        lock (_gate)
        {
            return !_players.TryGetValue(playerId, out Entry? player) || player.Maps.Count == 0 || player.Maps.Contains(mapId, StringComparer.Ordinal);
        }
    }

    /// <summary>Gives a player a new random token.</summary>
    /// <remarks>
    /// <para>Purpose: The token is what lets a player who holds a seat rejoin without the password. A new one replaces the old one.</para>
    /// <para>When to use: When a player gets a seat.</para>
    /// <para>Expected outcome: The 32 bytes of the token, or null when the player is not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    public byte[]? IssueToken(string playerId)
    {
        lock (_gate)
        {
            if (!_players.TryGetValue(playerId, out Entry? player))
            {
                return null;
            }

            player.Token = RandomNumberGenerator.GetBytes(32);
            return [.. player.Token];
        }
    }

    /// <summary>Ends a player's token.</summary>
    /// <remarks>
    /// <para>Purpose: A player who gives up the seat or is removed can no longer rejoin with the token, and no longer holds the seat. A player who is away and has no token is forgotten.</para>
    /// <para>When to use: When a seat is released, left or removed.</para>
    /// <para>Expected outcome: The token and the seat are gone. A player who is not connected is forgotten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    public void EndToken(string playerId)
    {
        lock (_gate)
        {
            if (!_players.TryGetValue(playerId, out Entry? player))
            {
                return;
            }

            player.Token = null;
            player.Seat = null;
            if (player.ConnectionId is null)
            {
                _players.Remove(playerId);
            }
        }
    }

    /// <summary>Gives a player a seat, and with it a token.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the seat for the player from now on, until the host opens it, and issues the token that lets the player return to it. Checking that nobody else keeps the seat and taking it are one step, so two claims at once cannot both succeed.</para>
    /// <para>When to use: By the session when a player who signed in claims an open seat.</para>
    /// <para>Expected outcome: True when the player holds the seat now. <paramref name="newToken"/> is a new token, or null when the player already held this seat with a token. False when another player keeps the seat or this player is not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    /// <param name="seat">The seat the player takes.</param>
    /// <param name="newToken">A copy of the token that was just issued, for the player.</param>
    public bool TryTakeSeat(string playerId, SeatId seat, out byte[]? newToken)
    {
        newToken = null;
        lock (_gate)
        {
            if (!_players.TryGetValue(playerId, out Entry? player) || _players.Values.Any(other => other.Seat == seat && !ReferenceEquals(other, player)))
            {
                return false;
            }

            if (player.Seat == seat && player.Token is not null)
            {
                return true;
            }

            player.Seat = seat;
            player.Token = RandomNumberGenerator.GetBytes(32);
            newToken = [.. player.Token];
            return true;
        }
    }

    /// <summary>Finds the seat that a player keeps.</summary>
    /// <remarks>
    /// <para>Purpose: A returning player gets this seat back.</para>
    /// <para>When to use: When a signed-in connection attaches to a session.</para>
    /// <para>Expected outcome: The seat, or null when the player keeps none or is not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    public SeatId? SeatOf(string playerId)
    {
        lock (_gate)
        {
            return _players.TryGetValue(playerId, out Entry? player) ? player.Seat : null;
        }
    }

    /// <summary>Finds the player who keeps a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a seat that is kept for somebody from one that is open, and lets the host name a player's seat in a release or a removal.</para>
    /// <para>When to use: By the session's seat rules.</para>
    /// <para>Expected outcome: The player's ID, or null when no player keeps the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public string? HolderOf(SeatId seat)
    {
        lock (_gate)
        {
            return _players.Values.FirstOrDefault(player => player.Seat == seat)?.Id;
        }
    }

    /// <summary>Reads a player's token.</summary>
    /// <remarks>
    /// <para>Purpose: The gate makes the proof again from it and compares.</para>
    /// <para>When to use: Only to check or make a proof. Never log or send it.</para>
    /// <para>Expected outcome: A copy of the token, or null when the player is unknown or has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    public byte[]? TokenOf(string playerId)
    {
        lock (_gate)
        {
            return _players.TryGetValue(playerId, out Entry? player) && player.Token is { } token ? [.. token] : null;
        }
    }

    /// <summary>Connects a player who holds a token.</summary>
    /// <remarks>
    /// <para>Purpose: A rejoin. The player's old connection, if the host still counts it, stays until a later change replaces it.</para>
    /// <para>When to use: By the gate once the token's proof is right.</para>
    /// <para>Expected outcome: The new connection, or null when the player is not known or has no token any more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID.</param>
    public PlayerConnection? TryRejoin(string playerId)
    {
        lock (_gate)
        {
            if (!_players.TryGetValue(playerId, out Entry? player) || player.Token is null)
            {
                return null;
            }

            player.ConnectionId = _nextConnection++;
            return new PlayerConnection(playerId, player.ConnectionId.Value);
        }
    }

    /// <summary>Marks a connection as ended.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a player with a token away, and forgets one without. A connection that a newer one replaced changes nothing.</para>
    /// <para>When to use: When a connection that the gate admitted ends, however it ends.</para>
    /// <para>Expected outcome: The register no longer counts the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="connection">The connection that ended.</param>
    public void Disconnect(PlayerConnection connection)
    {
        lock (_gate)
        {
            if (!_players.TryGetValue(connection.PlayerId, out Entry? player) || player.ConnectionId != connection.ConnectionId)
            {
                return;
            }

            player.ConnectionId = null;
            if (player.Token is null)
            {
                _players.Remove(connection.PlayerId);
                GameLog.Debug("A player without a seat was forgotten");
            }
        }
    }

    /// <summary>Moves each player's seat to its number in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A new match leaves empty seats out and renumbers the rest, so a player who held seat 3 in the lobby may hold seat 2 in the match. The token stays the same, so the player who drops and rejoins gets their own seat and never another player's.</para>
    /// <para>When to use: Once, when a lobby's start is carried out, before any connection is handed to the match.</para>
    /// <para>Expected outcome: Every held seat that is in <paramref name="numbers"/> has its new number. A player whose seat is not in it keeps nothing: the seat and the token end, and a player who is not connected is forgotten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="numbers">The lobby's seat number and the match's seat number of each seat that plays.</param>
    public void RemapSeats(IReadOnlyDictionary<int, int> numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        lock (_gate)
        {
            foreach (Entry player in _players.Values.ToArray())
            {
                if (player.Seat is not { } seat)
                {
                    continue;
                }

                if (numbers.TryGetValue(seat.Number, out int number))
                {
                    player.Seat = new SeatId(number);
                    continue;
                }

                player.Seat = null;
                player.Token = null;
                if (player.ConnectionId is null)
                {
                    _players.Remove(player.Id);
                }
            }
        }
    }

    /// <summary>Takes every player off their seat and keeps their tokens.</summary>
    /// <remarks>
    /// <para>Purpose: After a match the same people gather in a new lobby. The seats of the old match mean nothing there, and a player who was away at the end may still rejoin with the token.</para>
    /// <para>When to use: When a hosted game opens the next lobby.</para>
    /// <para>Expected outcome: No player holds a seat. A player keeps a token only if the player had one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ClearSeats()
    {
        lock (_gate)
        {
            foreach (Entry player in _players.Values)
            {
                player.Seat = null;
            }
        }
    }

    /// <summary>Lists the players in the order they signed in.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host name the first connected player, and lets tests see the register.</para>
    /// <para>When to use: By the sessions and by tests.</para>
    /// <para>Expected outcome: A copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<PlayerSnapshot> Players()
    {
        lock (_gate)
        {
            return [.. _players.Values.OrderBy(player => player.Order).Select(player => new PlayerSnapshot(player.Id, player.Name, player.Order, player.ConnectionId is not null, player.Token is not null, player.Seat))];
        }
    }

    /// <summary>One player.</summary>
    /// <remarks>
    /// <para>Purpose: The register's own record, changed only under its lock.</para>
    /// <para>When to use: Only inside <see cref="PlayerRegister"/>.</para>
    /// <para>Expected outcome: Never leaves the register.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Id">The player's ID.</param>
    /// <param name="FirstName">The cleaned name that the player signed in with.</param>
    /// <param name="Order">The place in the order of sign-in.</param>
    private sealed record Entry(string Id, string FirstName, long Order)
    {
        /// <summary>The name that the player is shown with, which the player may change.</summary>
        public string Name { get; set; } = FirstName;

        /// <summary>The IDs of the maps that the player has installed.</summary>
        public IReadOnlyList<string> Maps { get; set; } = [];

        /// <summary>The token, or null for a player without a seat.</summary>
        public byte[]? Token { get; set; }

        /// <summary>The seat that is kept for the player, or null.</summary>
        public SeatId? Seat { get; set; }

        /// <summary>The number of the current connection, or null while away.</summary>
        public long? ConnectionId { get; set; }
    }
}
