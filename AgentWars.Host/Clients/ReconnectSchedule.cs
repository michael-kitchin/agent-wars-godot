namespace AgentWars.Host.Clients;

/// <summary>When a client that lost its connection tries again.</summary>
/// <remarks>
/// <para>Purpose: Holds the attempts and waits as named constants in one place: ten attempts, waiting 1, 2, 4 and 8 seconds and then 15 between them. The first attempt follows the loss at once.</para>
/// <para>When to use: By <see cref="RemoteConnection"/> and its tests.</para>
/// <para>Expected outcome: A wait that grows then stays flat, so a host that restarts is found quickly and a host that is gone is not hammered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReconnectSchedule
{
    /// <summary>The attempts in one round.</summary>
    public const int Attempts = 10;

    /// <summary>The longest wait between two attempts.</summary>
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(15);

    /// <summary>Gives the wait before an attempt.</summary>
    /// <remarks>
    /// <para>Purpose: One function for the schedule.</para>
    /// <para>When to use: Before every attempt after the first.</para>
    /// <para>Expected outcome: Zero for the first attempt, then 1, 2, 4, 8, 15, 15 and so on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attempt">The attempt, from 1.</param>
    public static TimeSpan WaitBefore(int attempt) =>
        attempt <= 1 ? TimeSpan.Zero : attempt <= 5 ? TimeSpan.FromSeconds(1 << (attempt - 2)) : LongestWait;
}
