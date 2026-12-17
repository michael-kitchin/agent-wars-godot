using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks the per-thread mark of the sink's own writes.</summary>
/// <remarks>
/// <para>Purpose: The engine logger must ignore only the errors that the sink raises itself.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Nested writes count, an extra End is harmless, and other threads are not affected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OwnLogWritesTests
{
    /// <summary>Runs a body on a fresh thread so that no test leaves the mark on a pooled one.</summary>
    /// <remarks>
    /// <para>Purpose: The mark is per thread.</para>
    /// <para>When to use: In each test.</para>
    /// <para>Expected outcome: The body ran to its end and its exception, if any, is rethrown.</para>
    /// <para>Exceptions: Whatever the body throws.</para>
    /// </remarks>
    /// <param name="body">What to run.</param>
    private static void OnOwnThread(Action body)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                body();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromMinutes(5)));
        if (failure is not null)
        {
            throw new InvalidOperationException("The test body failed.", failure);
        }
    }

    /// <summary>Nested writes keep the mark until the last ends.</summary>
    /// <remarks>
    /// <para>Purpose: A write can start another.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Active after one End of two, inactive after the second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NestedWritesKeepTheMark()
    {
        OnOwnThread(() =>
        {
            OwnLogWrites.Begin();
            OwnLogWrites.Begin();
            OwnLogWrites.End();
            Assert.True(OwnLogWrites.IsActive);
            OwnLogWrites.End();
            Assert.False(OwnLogWrites.IsActive);
        });
    }

    /// <summary>An End with nothing begun changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The count never goes below none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Inactive, and a later Begin still marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExtraEndChangesNothing()
    {
        OnOwnThread(() =>
        {
            OwnLogWrites.End();
            Assert.False(OwnLogWrites.IsActive);
            OwnLogWrites.Begin();
            Assert.True(OwnLogWrites.IsActive);
            OwnLogWrites.End();
        });
    }

    /// <summary>Another thread does not see the mark.</summary>
    /// <remarks>
    /// <para>Purpose: Only the thread that writes is marked.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A second thread sees it inactive while the first is between Begin and End.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherThreadSeesNoMark()
    {
        OnOwnThread(() =>
        {
            OwnLogWrites.Begin();
            try
            {
                bool other = true;
                var thread = new Thread(() => other = OwnLogWrites.IsActive);
                thread.Start();
                Assert.True(thread.Join(TimeSpan.FromMinutes(5)));
                Assert.False(other);
                Assert.True(OwnLogWrites.IsActive);
            }
            finally
            {
                OwnLogWrites.End();
            }
        });
    }
}
