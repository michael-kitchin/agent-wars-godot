namespace HexToy.Logic.Tests;

/// <summary>Checks the reporting and cancellation contract of <see cref="BoardSurvey"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves progress arrives once for each hex and that cancelling stops the work.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class BoardSurveyTests
{
    /// <summary>Checks that every hex is reported once and the last report is complete.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the progress contract with no work time.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Seven reports with counts one to seven out of seven.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReportsOnceForEachHexAndReachesTheTotal()
    {
        var board = HexBoard.CreateHexagon(1);
        var reports = new List<SurveyProgress>();

        BoardSurvey.Run(board, TimeSpan.Zero, reports.Add, TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(1, 7).Select(count => new SurveyProgress(count, 7)), reports);
    }

    /// <summary>Checks that cancelling from inside a report stops the survey.</summary>
    /// <remarks>
    /// <para>Purpose: Proves cancellation is honored between hexes and raises the standard exception.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: An <see cref="OperationCanceledException"/> after exactly one report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CancellingInsideReportStopsReporting()
    {
        var board = HexBoard.CreateHexagon(1);
        using var source = new CancellationTokenSource();
        int reports = 0;

        Assert.Throws<OperationCanceledException>(() => BoardSurvey.Run(
            board,
            TimeSpan.Zero,
            _ =>
            {
                reports++;
                source.Cancel();
            },
            source.Token));

        Assert.Equal(1, reports);
    }
}
