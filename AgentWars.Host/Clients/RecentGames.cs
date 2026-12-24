using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Core.Network;
using AgentWars.Host.Keys;

namespace AgentWars.Host.Clients;

/// <summary>The hosts that the player joined lately, kept between runs.</summary>
/// <remarks>
/// <para>Purpose: Remembers up to eight hosts with the token that lets the player back into the same seat. The whole file is encrypted for this user with the key file's cipher, in its own file beside the key file. Where the cipher cannot store, the list lives in memory only. The password is never stored.</para>
/// <para>When to use: One per client, with the folder that holds the key file. The code that joins calls <see cref="Remember"/> when a seat's token arrives, and <see cref="ForgetToken"/> when the host says the seat is gone.</para>
/// <para>Expected outcome: A missing, damaged, newer or foreign file loads as an empty list, and a file that is too big is not read. Nothing logs an address, a name, a token or an exception's message.</para>
/// <para>Exceptions: None; a failure logs one line and the list carries on in memory.</para>
/// </remarks>
public sealed class RecentGames
{
    /// <summary>The name of the file in the folder.</summary>
    public const string FileName = "recent-games.bin";

    /// <summary>The most entries that are kept.</summary>
    public const int MaxEntries = 8;

    /// <summary>The newest layout this program writes and reads.</summary>
    private const byte Version = 1;

    /// <summary>The biggest file that is read, far above eight entries.</summary>
    private const int MaxFileBytes = 64 * 1024;

    /// <summary>The longest name that is kept for a player.</summary>
    private const int MaxNameLength = 64;

    /// <summary>The longest ID or token that is kept, in bytes or characters.</summary>
    private const int MaxIdLength = 128;

    /// <summary>The four bytes that begin the file.</summary>
    private static readonly byte[] Mark = [(byte)'A', (byte)'W', (byte)'R', (byte)'G'];

    /// <summary>The full path of the file, which is never logged.</summary>
    private readonly string _path;

    /// <summary>Encrypts the list before it is written and decrypts it when read.</summary>
    private readonly IKeyCipher _cipher;

    /// <summary>Gives the time of a use.</summary>
    private readonly TimeProvider _time;

    /// <summary>Guards the list, which the screen and the connection both touch.</summary>
    private readonly object _gate = new();

    /// <summary>The entries, newest first.</summary>
    private List<RecentGame> _entries = [];

    /// <summary>Makes the list and reads the file.</summary>
    /// <remarks>
    /// <para>Purpose: Names the folder and the cipher, and loads what the last run kept.</para>
    /// <para>When to use: Once, at the start of the client. Tests give a cipher, a folder and a clock.</para>
    /// <para>Expected outcome: The list holds the entries of the file, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder that holds the file.</param>
    /// <param name="cipher">The cipher, or null for the system's own.</param>
    /// <param name="time">The clock of the last use, or null for the system's.</param>
    public RecentGames(string folder, IKeyCipher? cipher = null, TimeProvider? time = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _path = Path.Combine(folder, FileName);
        _cipher = cipher ?? KeyFile.ChooseCipher();
        _time = time ?? TimeProvider.System;
        _entries = Load();
    }

    /// <summary>Says whether this system keeps the list between runs.</summary>
    /// <remarks>
    /// <para>Purpose: A screen can say that the list is kept in memory only.</para>
    /// <para>When to use: When the list is drawn.</para>
    /// <para>Expected outcome: False for the memory-only choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStore => _cipher.CanStore;

    /// <summary>The entries, newest first.</summary>
    /// <remarks>
    /// <para>Purpose: The title screen's list.</para>
    /// <para>When to use: When the list is drawn.</para>
    /// <para>Expected outcome: A copy of at most <see cref="MaxEntries"/> entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<RecentGame> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>Remembers a host and puts it first.</summary>
    /// <remarks>
    /// <para>Purpose: Records a join, with the token when the player holds a seat. An older entry for the same address and port is replaced, and the oldest entries beyond eight are dropped.</para>
    /// <para>When to use: After a sign-in, and again when a seat's token arrives.</para>
    /// <para>Expected outcome: The entry is first and the file is written when this system keeps one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host name or address as typed.</param>
    /// <param name="port">The port.</param>
    /// <param name="name">The name used there.</param>
    /// <param name="token">The token to rejoin with, or null.</param>
    public void Remember(string host, int port, string name, RejoinToken? token)
    {
        ArgumentException.ThrowIfNullOrEmpty(host);
        var entry = new RecentGame { Host = host, Port = port, Name = name, LastUsed = _time.GetUtcNow(), RunId = token?.RunId, PlayerId = token?.PlayerId, Token = token?.Token };
        if (!IsKept(entry))
        {
            return;
        }

        lock (_gate)
        {
            _entries = [entry, .. _entries.Where(other => !SameHost(other, host, port))];
            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
            }

            Save();
        }
    }

    /// <summary>Drops the token of one host and keeps the entry.</summary>
    /// <remarks>
    /// <para>Purpose: A player who was removed, or whose host left or stopped, can no longer rejoin, but may join again with the password.</para>
    /// <para>When to use: When the host's goodbye says the seat is gone.</para>
    /// <para>Expected outcome: The entry has no token. Nothing happens for an address that is not listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host name or address as typed.</param>
    /// <param name="port">The port.</param>
    public void ForgetToken(string host, int port)
    {
        lock (_gate)
        {
            int index = _entries.FindIndex(entry => SameHost(entry, host, port));
            if (index >= 0 && _entries[index].HasToken)
            {
                _entries[index] = _entries[index] with { RunId = null, PlayerId = null, Token = null };
                Save();
            }
        }
    }

    /// <summary>Removes one host from the list.</summary>
    /// <remarks>
    /// <para>Purpose: The player clears an entry.</para>
    /// <para>When to use: When the player asks.</para>
    /// <para>Expected outcome: The entry is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host name or address as typed.</param>
    /// <param name="port">The port.</param>
    public void Remove(string host, int port)
    {
        lock (_gate)
        {
            if (_entries.RemoveAll(entry => SameHost(entry, host, port)) > 0)
            {
                Save();
            }
        }
    }

    /// <summary>Tells whether an entry is the same host.</summary>
    /// <remarks>
    /// <para>Purpose: Host names are compared without regard to case, as the system does.</para>
    /// <para>When to use: By the methods that find an entry.</para>
    /// <para>Expected outcome: True for the same host and port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <param name="host">The host name.</param>
    /// <param name="port">The port.</param>
    private static bool SameHost(RecentGame entry, string host, int port) =>
        entry.Port == port && string.Equals(entry.Host, host, StringComparison.OrdinalIgnoreCase);

    /// <summary>Tells whether an entry is within the bounds that a stored one keeps.</summary>
    /// <remarks>
    /// <para>Purpose: The same bounds hold when an entry is made and when a file is read, so a stored list can never hold what the program would not have written.</para>
    /// <para>When to use: By <see cref="Remember"/> and <see cref="Load"/>.</para>
    /// <para>Expected outcome: False for an empty or long field, a port out of range or a token without its run and player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private static bool IsKept(RecentGame entry) =>
        entry.Host is { Length: > 0 and <= HostAddress.MaxTextLength }
        && entry.Port is >= 1 and <= 65535
        && entry.Name.Length <= MaxNameLength
        && (entry.PlayerId?.Length ?? 0) <= MaxIdLength
        && (entry.RunId?.Length ?? 0) <= MaxIdLength
        && (entry.Token?.Length ?? 0) <= MaxIdLength
        && ((entry.RunId is null && entry.PlayerId is null && entry.Token is null) || entry.HasToken);

    /// <summary>Reads the file.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the list from the last run.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The entries, or none when the file is missing, too big, damaged, newer than this program or another user's. A bad file logs one line without content or path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private List<RecentGame> Load()
    {
        if (!_cipher.CanStore || !File.Exists(_path))
        {
            return [];
        }

        try
        {
            if (new FileInfo(_path).Length > MaxFileBytes)
            {
                GameLog.Info("The recent games file is too big to read");
                return [];
            }

            byte[] file = File.ReadAllBytes(_path);
            if (file.Length <= Mark.Length + 1 || !file.AsSpan(0, Mark.Length).SequenceEqual(Mark) || file[Mark.Length] != Version)
            {
                GameLog.Info("The recent games file is not one this program can read");
                return [];
            }

            byte[] plain = _cipher.Decrypt(file[(Mark.Length + 1)..]);
            StoredGame[]? stored = JsonSerializer.Deserialize<StoredGame[]>(plain);
            return [.. (stored ?? []).Take(MaxEntries).Select(game => game.ToEntry()).Where(entry => entry is not null && IsKept(entry)).Select(entry => entry!)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException or JsonException or FormatException or ArgumentException)
        {
            GameLog.Info("The recent games file could not be read ({0})", exception.GetType().Name);
            return [];
        }
    }

    /// <summary>Writes the file, when this system keeps one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the list for the next run. The encrypted bytes go to a temporary file that then replaces the real one.</para>
    /// <para>When to use: After every change, with the gate held.</para>
    /// <para>Expected outcome: The file is written, or one log line says that it was not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Save()
    {
        if (!_cipher.CanStore)
        {
            return;
        }

        try
        {
            byte[] plain = JsonSerializer.SerializeToUtf8Bytes(_entries.Select(StoredGame.From).ToArray());
            AtomicFile.Write(_path, Mark, new[] { Version }, _cipher.Encrypt(plain));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            GameLog.Info("The recent games were not saved ({0})", exception.GetType().Name);
        }
    }

    /// <summary>The stored shape of an entry.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the fields in a form that the JSON reader can fill, with the bytes as text.</para>
    /// <para>When to use: By <see cref="Load"/> and <see cref="Save"/> only.</para>
    /// <para>Expected outcome: A value that converts to and from an entry.</para>
    /// <para>Exceptions: <see cref="FormatException"/> from <see cref="ToEntry"/> for bytes that are not base 64.</para>
    /// </remarks>
    private sealed record StoredGame(string? Host, int Port, string? Name, DateTimeOffset LastUsed, string? RunId, string? PlayerId, string? Token)
    {
        /// <summary>Makes the stored shape of an entry.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the bytes into text.</para>
        /// <para>When to use: By <see cref="Save"/>.</para>
        /// <para>Expected outcome: The stored shape.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entry">The entry.</param>
        public static StoredGame From(RecentGame entry) =>
            new(entry.Host, entry.Port, entry.Name, entry.LastUsed, entry.RunId is null ? null : Convert.ToBase64String(entry.RunId), entry.PlayerId, entry.Token is null ? null : Convert.ToBase64String(entry.Token));

        /// <summary>Makes the entry, or nothing when a field is missing.</summary>
        /// <remarks>
        /// <para>Purpose: Turns the text back into bytes.</para>
        /// <para>When to use: By <see cref="Load"/>.</para>
        /// <para>Expected outcome: The entry, or null for a record with no host or name.</para>
        /// <para>Exceptions: <see cref="FormatException"/> for text that is not base 64.</para>
        /// </remarks>
        public RecentGame? ToEntry() =>
            Host is null || Name is null
                ? null
                : new RecentGame { Host = Host, Port = Port, Name = Name, LastUsed = LastUsed, RunId = RunId is null ? null : Convert.FromBase64String(RunId), PlayerId = PlayerId, Token = Token is null ? null : Convert.FromBase64String(Token) };
    }
}
