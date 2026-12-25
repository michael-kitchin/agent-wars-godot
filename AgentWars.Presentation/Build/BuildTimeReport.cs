using System.Collections.Immutable;
using System.Text.Json;

namespace AgentWars.Presentation.Build;

/// <summary>One timed build edit of many hexes.</summary>
/// <remarks>
/// <para>Purpose: Holds what the <c>buildtime=</c> trial counted and timed for one press of Edit Selected.</para>
/// <para>When to use: One for each run, in a <see cref="BuildTimeReport"/>.</para>
/// <para>Expected outcome: An immutable value. Both times end at the start of the frame after the one that showed the last answering view, so that frame's layout and drawing count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BuildTimeRun
{
    /// <summary>The milliseconds from the press of Edit Selected to the last view, the camera's glide included.</summary>
    public required double PressToLastViewMs { get; init; }

    /// <summary>The milliseconds from the first edit raised to the last view, which leaves the glide out.</summary>
    public required double FirstEditToLastViewMs { get; init; }

    /// <summary>The edits raised.</summary>
    public required int Edits { get; init; }

    /// <summary>The requests that carried the edits.</summary>
    public required int Requests { get; init; }

    /// <summary>The views that the client showed.</summary>
    public required int ViewsShown { get; init; }

    /// <summary>The waiting views that the client skipped for a newer one.</summary>
    public required int ViewsSkipped { get; init; }
}

/// <summary>What the <c>buildtime=</c> trial writes to its file.</summary>
/// <remarks>
/// <para>Purpose: Keeps the runs, their medians and, when the trial could not finish, why.</para>
/// <para>When to use: Once, when the trial ends.</para>
/// <para>Expected outcome: An immutable value that <see cref="ToJson"/> writes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Runs">The finished runs, in order.</param>
/// <param name="Refusal">Why the trial stopped short, or null when every run finished.</param>
public sealed record BuildTimeReport(ImmutableArray<BuildTimeRun> Runs, string? Refusal)
{
    /// <summary>The number of runs of one trial, whose medians steady the numbers.</summary>
    public const int RunCount = 5;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true, NewLine = "\n" };

    /// <summary>The median of <see cref="BuildTimeRun.PressToLastViewMs"/>, or 0 with no run.</summary>
    public double MedianPressToLastViewMs => Median(Runs.Select(run => run.PressToLastViewMs));

    /// <summary>The median of <see cref="BuildTimeRun.FirstEditToLastViewMs"/>, or 0 with no run.</summary>
    public double MedianFirstEditToLastViewMs => Median(Runs.Select(run => run.FirstEditToLastViewMs));

    /// <summary>Writes the report as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: A file that a person and a script can both read.</para>
    /// <para>When to use: When the trial ends.</para>
    /// <para>Expected outcome: Indented JSON with camel-case names, <c>\n</c> line endings and invariant numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ToJson() => JsonSerializer.Serialize(this, Json);

    private static double Median(IEnumerable<double> values)
    {
        double[] sorted = [.. values.Order()];
        if (sorted.Length == 0)
        {
            return 0;
        }

        int middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
