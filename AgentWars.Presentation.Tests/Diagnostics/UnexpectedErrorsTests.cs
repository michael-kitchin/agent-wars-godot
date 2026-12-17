using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks the count of unexpected errors and the one notice.</summary>
/// <remarks>
/// <para>Purpose: The notice shows once per run, however many threads report.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: One true for the notice after a report, and an exact count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnexpectedErrorsTests
{
    /// <summary>No report means no notice, and no notice is used up.</summary>
    /// <remarks>
    /// <para>Purpose: Asking early must not spend the one notice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: False, and still true once an error comes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoReportGivesNoNotice()
    {
        var errors = new UnexpectedErrors();
        Assert.False(errors.TakeNotice());
        Assert.False(errors.TakeNotice());
        errors.Report();
        Assert.True(errors.TakeNotice());
    }

    /// <summary>A report gives one notice and then none.</summary>
    /// <remarks>
    /// <para>Purpose: The notice shows once per run.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True, then false, even after more reports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReportGivesOneNotice()
    {
        var errors = new UnexpectedErrors();
        errors.Report();
        Assert.True(errors.TakeNotice());
        Assert.False(errors.TakeNotice());
        errors.Report();
        Assert.False(errors.TakeNotice());
        Assert.Equal(2, errors.Count);
    }

    /// <summary>Many threads report and ask at once.</summary>
    /// <remarks>
    /// <para>Purpose: The engine logger reports from any thread.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The count is exact and exactly one call of all returned true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ManyThreadsGiveOneNoticeAndAnExactCount()
    {
        const int Threads = 8;
        const int Reports = 1000;
        var errors = new UnexpectedErrors();
        int taken = 0;
        var reporters = Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
        {
            for (int i = 0; i < Reports; i++)
            {
                errors.Report();
            }
        })).ToList();
        var askers = Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
        {
            for (int i = 0; i < Reports; i++)
            {
                if (errors.TakeNotice())
                {
                    Interlocked.Increment(ref taken);
                }
            }
        })).ToList();
        foreach (Thread thread in reporters.Concat(askers))
        {
            thread.Start();
        }

        foreach (Thread thread in reporters.Concat(askers))
        {
            Assert.True(thread.Join(TimeSpan.FromMinutes(5)));
        }

        if (errors.TakeNotice())
        {
            taken++;
        }

        Assert.Equal(Threads * Reports, errors.Count);
        Assert.Equal(1, taken);
    }
}
