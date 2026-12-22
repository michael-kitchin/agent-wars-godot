using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Connections;

/// <summary>Counts refused connections and logs them once a minute for each reason.</summary>
/// <remarks>
/// <para>Purpose: A stranger who connects over and over cannot fill the log. Each line holds a reason and a count, and never an address or anything that the stranger sent.</para>
/// <para>When to use: One for each host. Every refusal, in the gate or before it, is recorded here.</para>
/// <para>Expected outcome: The first refusal of a reason is logged at once, later ones are added up, and the sum is logged when a minute has passed since the last line, or at <see cref="Flush"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock, so tests can move time by hand.</param>
public sealed class RefusalLog(TimeProvider time)
{
    /// <summary>Guards the counts.</summary>
    /// <remarks>
    /// <para>Purpose: Many connections end at once.</para>
    /// <para>When to use: Around every read and write of the dictionaries.</para>
    /// <para>Expected outcome: Never held while waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>The refusals not yet logged, for each reason.</summary>
    /// <remarks>
    /// <para>Purpose: The sums.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: Only reasons with a count above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<RefusalReason, int> _pending = [];

    /// <summary>When each reason was last logged.</summary>
    /// <remarks>
    /// <para>Purpose: Spaces the lines of one reason a minute apart.</para>
    /// <para>When to use: Under <see cref="_gate"/>.</para>
    /// <para>Expected outcome: One entry for each reason that was logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<RefusalReason, DateTimeOffset> _lastLogged = [];

    /// <summary>Records a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Counts it, and logs it when its reason has been quiet for a minute.</para>
    /// <para>When to use: Each time a connection is refused or closed unread.</para>
    /// <para>Expected outcome: At most one line a minute for each reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    public void Record(RefusalReason reason)
    {
        int? count = null;
        lock (_gate)
        {
            _pending[reason] = _pending.GetValueOrDefault(reason) + 1;
            DateTimeOffset now = time.GetUtcNow();
            if (!_lastLogged.TryGetValue(reason, out DateTimeOffset last) || now - last >= SignInLimits.RefusalLogInterval)
            {
                count = _pending[reason];
                _pending.Remove(reason);
                _lastLogged[reason] = now;
            }
        }

        if (count is { } total)
        {
            Write(reason, total);
        }
    }

    /// <summary>Logs the counts that were held back.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the refusals of the last minute when the accepting ends.</para>
    /// <para>When to use: When the accept loop ends.</para>
    /// <para>Expected outcome: One line for each reason that has a count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Flush()
    {
        KeyValuePair<RefusalReason, int>[] held;
        lock (_gate)
        {
            held = [.. _pending];
            _pending.Clear();
        }

        foreach ((RefusalReason reason, int count) in held)
        {
            Write(reason, count);
        }
    }

    /// <summary>Writes one line.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the wording once.</para>
    /// <para>When to use: By <see cref="Record"/> and <see cref="Flush"/>.</para>
    /// <para>Expected outcome: A line with a count and a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    /// <param name="count">The number of connections.</param>
    private static void Write(RefusalReason reason, int count) =>
        GameLog.Info("{0} connection(s) were refused ({1})", count, RefusalTexts.Phrase(reason));
}
