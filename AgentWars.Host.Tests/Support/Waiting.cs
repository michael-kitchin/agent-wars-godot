namespace AgentWars.Host.Tests.Support;

/// <summary>Waits for a condition in a test.</summary>
/// <remarks>
/// <para>Purpose: Tests wait for what they need and never for a time. The limit only catches a hang.</para>
/// <para>When to use: Wherever a test needs another task to get somewhere.</para>
/// <para>Expected outcome: Returns when the condition is true.</para>
/// <para>Exceptions: An assertion failure after five minutes.</para>
/// </remarks>
internal static class Waiting
{
    /// <summary>Waits until a condition is true.</summary>
    /// <remarks>
    /// <para>Purpose: Polls the condition every few milliseconds.</para>
    /// <para>When to use: After something that must come true by itself.</para>
    /// <para>Expected outcome: Returns when the condition is true.</para>
    /// <para>Exceptions: An assertion failure after the limit, five minutes unless one is given.</para>
    /// </remarks>
    /// <param name="condition">The condition.</param>
    /// <param name="what">What was waited for, for the failure text.</param>
    /// <param name="limit">How long to wait before the test fails. Five minutes when left out. It only catches a hang.</param>
    /// <param name="pollMilliseconds">How long to sleep between looks at the condition.</param>
    public static async Task UntilAsync(Func<bool> condition, string what = "the condition", TimeSpan? limit = null, int pollMilliseconds = 5)
    {
        DateTime deadline = DateTime.UtcNow + (limit ?? TimeSpan.FromMinutes(5));
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, $"{what} did not come true.");
            await Task.Delay(pollMilliseconds, TestContext.Current.CancellationToken);
        }
    }
}
