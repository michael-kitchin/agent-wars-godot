using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>Counts the matches that are still closing, so that the program does not end before their files are written.</summary>
/// <remarks>
/// <para>Purpose: A match closes on the thread pool, and its last turns are written there. A program that ends at once cuts that off and loses them.</para>
/// <para>When to use: One for the whole client. Every close of a match goes through <see cref="Run"/>, and a quit asks <see cref="MayQuit"/> each frame.</para>
/// <para>Expected outcome: The program ends as soon as the last match is closed, and never waits longer than <see cref="Limit"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PendingClosings
{
    /// <summary>The longest time a quit waits.</summary>
    /// <remarks>
    /// <para>Purpose: A disk that hangs must not keep the window open. At most a few steps wait, and each is written in a fraction of a second.</para>
    /// <para>When to use: By <see cref="MayQuit"/>.</para>
    /// <para>Expected outcome: Ten seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    /// <summary>How many matches are closing.</summary>
    private int _running;

    /// <summary>How many matches are still closing.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the quit whether there is anything to wait for, and the log how much was cut off.</para>
    /// <para>When to use: On any thread.</para>
    /// <para>Expected outcome: Zero when every file is closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => Volatile.Read(ref _running);

    /// <summary>Closes a match on the thread pool and counts it until it has ended.</summary>
    /// <remarks>
    /// <para>Purpose: The caller, which is the main thread, never waits for a file.</para>
    /// <para>When to use: Once for each match, when it is left or the program quits.</para>
    /// <para>Expected outcome: The match counts from this call on, before the work has started. A close that fails is logged and no longer counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="close">Closes the match.</param>
    public void Run(Func<Task> close)
    {
        ArgumentNullException.ThrowIfNull(close);
        Interlocked.Increment(ref _running);
        _ = Task.Run(async () =>
        {
            try
            {
                await close().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                // No filter here: a close that no longer runs must not hold up a quit.
                GameLog.Error(exception, "Closing the match failed");
            }
            finally
            {
                Interlocked.Decrement(ref _running);
            }
        });
    }

    /// <summary>Tells whether the program may end now.</summary>
    /// <remarks>
    /// <para>Purpose: The one rule of a quit: every match is closed, or the limit has passed.</para>
    /// <para>When to use: Each frame after a quit was asked for.</para>
    /// <para>Expected outcome: True at once when no match is closing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="waited">How long the quit has waited.</param>
    public bool MayQuit(TimeSpan waited) => Count == 0 || waited >= Limit;
}
