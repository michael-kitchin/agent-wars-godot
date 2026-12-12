using System.Diagnostics;
using System.Globalization;

namespace HexToy.Logic;

/// <summary>A deliberately slow, CPU-bound pass over the board, used to prove the interface stays responsive.</summary>
/// <remarks>
/// <para>Purpose: Stands in for real background work, such as a model call or a database write. A sleep would not do, because it would not show that the main thread is free while another thread is busy.</para>
/// <para>When to use: Run it on a worker thread, never on the main thread.</para>
/// <para>Expected outcome: Reports once for each hex and stops promptly when cancelled.</para>
/// </remarks>
public static class BoardSurvey
{
    /// <summary>Surveys every hex, spending a set time on each.</summary>
    /// <remarks>
    /// <para>Purpose: For each hex it repeatedly sums the distances to all other hexes until the work time has passed. It checks the cancellation token before each hex and inside that loop, then reports.</para>
    /// <para>When to use: From a background task. It is synchronous, and it blocks its thread until it finishes or is cancelled.</para>
    /// <para>Expected outcome: One report for each hex, the last with all hexes completed.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The board or the report callback is null.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled before the survey finished.</exception>
    public static void Run(
        HexBoard board,
        TimeSpan workPerHex,
        Action<SurveyProgress> report,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(report);

        int completed = 0;
        foreach (HexCoordinate hex in board.Hexes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SpendWork(board, hex, workPerHex, cancellationToken);
            completed++;
            report(new SurveyProgress(completed, board.Hexes.Length));
        }
    }

    /// <summary>Keeps one thread busy summing distances from a hex until the work time has passed.</summary>
    /// <remarks>
    /// <para>Purpose: Burns real CPU time for one hex.</para>
    /// <para>When to use: Only from <see cref="Run"/>.</para>
    /// <para>Expected outcome: Returns once the time has passed, or throws if cancelled.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled during the loop.</exception>
    private static void SpendWork(HexBoard board, HexCoordinate hex, TimeSpan workPerHex, CancellationToken cancellationToken)
    {
        long checksum = 0;
        long start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < workPerHex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (HexCoordinate other in board.Hexes)
            {
                checksum += hex.DistanceTo(other);
            }
        }

        // Reading the sum keeps the compiler from removing the loop as unused work.
        GC.KeepAlive(checksum.ToString(CultureInfo.InvariantCulture));
    }
}
