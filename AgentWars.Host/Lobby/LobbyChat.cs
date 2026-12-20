using System.Collections.Immutable;
using AgentWars.Core.Replies;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Lobby;

/// <summary>The chat of a lobby.</summary>
/// <remarks>
/// <para>Purpose: Keeps the last 100 lines and checks each new one: at most 300 characters, no control character, and no more than one line a second from a player after a burst of five.</para>
/// <para>When to use: One for each lobby. Only the lobby's own loop calls it.</para>
/// <para>Expected outcome: Lines are never logged or saved, and are dropped when the match starts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock of the limit.</param>
internal sealed class LobbyChat(TimeProvider time)
{
    /// <summary>The longest line.</summary>
    public const int MaxLength = 300;

    /// <summary>How many lines are kept for a player who arrives later.</summary>
    public const int Kept = 100;

    /// <summary>How many lines a player may write at once.</summary>
    private const double Burst = 5;

    /// <summary>The lines that are kept.</summary>
    private readonly Queue<LobbyChatLine> _lines = new();

    /// <summary>What each writer has left of the limit.</summary>
    private readonly Dictionary<ClientConnection, (double Tokens, long Stamp)> _buckets = [];

    /// <summary>Lists the kept lines.</summary>
    /// <remarks>
    /// <para>Purpose: A player who arrives late reads what was said.</para>
    /// <para>When to use: When a client attaches.</para>
    /// <para>Expected outcome: Up to 100 lines, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<LobbyChatLine> History => [.. _lines];

    /// <summary>Adds a line if it passes the checks.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the chat short, plain and slow.</para>
    /// <para>When to use: On a chat request.</para>
    /// <para>Expected outcome: The line, or a rejection that says why not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sender">The writer.</param>
    /// <param name="name">The name the line is shown with.</param>
    /// <param name="text">The text that was sent.</param>
    /// <param name="line">The line that was added.</param>
    public RequestRejected? TryAdd(ClientConnection sender, string name, string text, out LobbyChatLine? line)
    {
        line = null;
        string trimmed = text?.Trim() ?? string.Empty;
        bool refused = trimmed.Length == 0 || trimmed.Length > MaxLength || trimmed.Any(char.IsControl);

        // Marks that turn or hide text, and the line breaks that are not control characters, go as they do from a message in a match.
        trimmed = refused ? trimmed : SideMessageText.Clean(trimmed, MaxLength);
        if (refused || trimmed.Length == 0)
        {
            return new RequestRejected(RejectionReason.LobbyRefused, "A chat line has 1 to 300 characters and no control characters.");
        }

        long now = time.GetTimestamp();
        (double tokens, long stamp) = _buckets.TryGetValue(sender, out var bucket) ? bucket : (Burst, now);
        tokens = Math.Min(Burst, tokens + time.GetElapsedTime(stamp, now).TotalSeconds);
        if (tokens < 1)
        {
            _buckets[sender] = (tokens, now);
            return new RequestRejected(RejectionReason.TooFast, "You are writing too fast.");
        }

        _buckets[sender] = (tokens - 1, now);
        line = new LobbyChatLine(name, trimmed);
        _lines.Enqueue(line);
        while (_lines.Count > Kept)
        {
            _lines.Dequeue();
        }

        return null;
    }

    /// <summary>Forgets a writer.</summary>
    /// <remarks>
    /// <para>Purpose: A client that left needs no limit.</para>
    /// <para>When to use: When a client drops.</para>
    /// <para>Expected outcome: The writer's bucket is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sender">The writer.</param>
    public void Forget(ClientConnection sender) => _buckets.Remove(sender);
}
