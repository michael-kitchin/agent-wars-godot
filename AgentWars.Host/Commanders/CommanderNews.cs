using AgentWars.Core.Logging;

namespace AgentWars.Host.Commanders;

/// <summary>The queue that the client polls for news about the commanders.</summary>
/// <remarks>
/// <para>Purpose: Statuses, activity lines and stop reasons arrive from the session loop and from the threads that run consultations, and the client reads them from its frame, like the views.</para>
/// <para>When to use: One for each match. The client calls <see cref="TryRead"/> until it returns false.</para>
/// <para>Expected outcome: Thread safe. If the client does not read, at most 10,000 items wait: the oldest are dropped and one line says so.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderNews
{
    /// <summary>The most items that may wait.</summary>
    internal const int Limit = 10_000;

    /// <summary>Guards the queue and the dropped count, since items arrive from several threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The items that wait to be read, oldest first.</summary>
    private readonly Queue<CommanderNewsItem> _items = new();

    /// <summary>How many items were dropped since the client last read, which the next read reports in one line.</summary>
    private int _dropped;

    /// <summary>The time of the item whose arrival dropped the last one, given to the line that reports the drops.</summary>
    private DateTimeOffset _droppedAt;

    /// <summary>Takes the next item without waiting.</summary>
    /// <remarks>
    /// <para>Purpose: The client's poll.</para>
    /// <para>When to use: From the client's thread, each frame.</para>
    /// <para>Expected outcome: True with the oldest item. When items were dropped, the first item says how many.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    public bool TryRead(out CommanderNewsItem? item)
    {
        lock (_gate)
        {
            if (_dropped > 0)
            {
                item = new CommanderNewsItem(CommanderNewsKind.Line, _droppedAt) { Text = $"{_dropped} older entries of the activity log were dropped because they were not read." };
                _dropped = 0;
                return true;
            }

            return _items.TryDequeue(out item);
        }
    }

    /// <summary>Adds an item.</summary>
    /// <remarks>
    /// <para>Purpose: The host's side of the queue.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The item waits to be read. The oldest is dropped when the queue is full.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    internal void Post(CommanderNewsItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        lock (_gate)
        {
            if (_items.Count >= Limit)
            {
                _items.Dequeue();
                _dropped++;
                _droppedAt = item.At;
                GameLog.Trace("Dropped the oldest news about the commanders");
            }

            _items.Enqueue(item);
        }
    }
}
