using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>When neighboring city blocks and heaps are drawn as one, and how the city's marks follow.</summary>
/// <remarks>
/// <para>Purpose: The one place for the numbers and rules of the merge. A step is how many street squares along each side one block or heap stands for, and it follows how large a street square is on screen, so that a city keeps reading as buildings as the view pulls back. Nothing merges while the close view shows.</para>
/// <para>When to use: By the strategic map each frame. Battles never merge.</para>
/// <para>Expected outcome: The same step for the same square size, distance and current step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityMergeScale
{
    /// <summary>The camera distance at which the close view ends while zooming out.</summary>
    public const double CloseEnd = CameraPose.MinDistance / CloseViewGate.ReachableHide;

    /// <summary>The square size, in pixels, below which blocks merge outside the close view.</summary>
    public const double MergePixels = 15.0;

    /// <summary>The square size, in pixels, from which the street lines show in full, unless the nearest zoom is smaller than that.</summary>
    public const double FullLinePixels = 19.0;

    /// <summary>The most that a square must grow past a boundary before a finer step returns, in pixels.</summary>
    private const double MostHold = 1.0;

    /// <summary>The share of a boundary that the hold takes where a whole pixel would be too much.</summary>
    private const double HoldShare = 0.1;

    /// <summary>How much larger a light or a plume gets for each square along a group's side.</summary>
    private const double GrowthPerSquare = 0.45;

    /// <summary>The step from which lights and plumes stop growing.</summary>
    private const int LastGrowingStep = 4;

    /// <summary>Gets the steps, from the single block to the widest group.</summary>
    public static ImmutableArray<int> Steps { get; } = [1, 2, 3, 4, 6, 8];

    /// <summary>The square size below which each step after the first applies, in the order of <see cref="Steps"/>.</summary>
    private static readonly ImmutableArray<double> Below = [double.PositiveInfinity, MergePixels, 8.0, 5.0, 3.3, 2.5];

    /// <summary>Gives the width of a street square on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The merge step and the street lines follow how large a square is on screen.</para>
    /// <para>When to use: Each frame, before the step is chosen.</para>
    /// <para>Expected outcome: The size in pixels, as at the middle of a view that looks straight down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="squareSize">The square's side in world units.</param>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The height of the view in pixels.</param>
    public static double SquarePixels(double squareSize, double distance, double viewportHeight) =>
        squareSize * viewportHeight / (2.0 * distance * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0));

    /// <summary>Gives the square size that decides whether anything merges, which never falls below the boundary while the close view shows.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may merge in the close view, however small its squares are on screen.</para>
    /// <para>When to use: To decide whether anything merges and how strong the street lines are.</para>
    /// <para>Expected outcome: The larger of the real size and the size that holds the close view at a single block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="squarePixels">The square's size on screen (<see cref="SquarePixels"/>).</param>
    /// <param name="distance">The camera's distance.</param>
    public static double NearPixels(double squarePixels, double distance) => Math.Max(squarePixels, MergePixels * CloseEnd / distance);

    /// <summary>Gives the step of a square size with no hold.</summary>
    /// <remarks>
    /// <para>Purpose: The one table of pixel boundaries.</para>
    /// <para>When to use: Through StepFor, which adds the hold.</para>
    /// <para>Expected outcome: One of Steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="squarePixels">The square's size on screen.</param>
    /// <param name="distance">The camera's distance.</param>
    public static int TableStep(double squarePixels, double distance)
    {
        if (NearPixels(squarePixels, distance) >= MergePixels)
        {
            return 1;
        }

        int index = 1;
        while (index + 1 < Steps.Length && squarePixels < Below[index + 1])
        {
            index++;
        }

        return Steps[index];
    }

    /// <summary>Gives the step to show, which holds on to a coarser one until the view is clearly past its boundary.</summary>
    /// <remarks>
    /// <para>Purpose: A camera that rests near a boundary must not flicker. A coarser step applies at once, and a finer one only once the squares are a hold past the boundary. In the close view the step goes straight to 1, because a small window never reaches the finer boundaries there.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: One of <see cref="Steps"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="squarePixels">The square's size on screen.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="current">The step shown now, or null for none.</param>
    public static int StepFor(double squarePixels, double distance, int? current)
    {
        int table = TableStep(squarePixels, distance);
        if (current is not { } shown || table >= shown)
        {
            return table;
        }

        if (NearPixels(squarePixels, distance) >= MergePixels + Hold(MergePixels))
        {
            return 1;
        }

        int index = Steps.IndexOf(shown);
        while (Steps[index] > Math.Max(table, Steps[1]) && squarePixels >= Below[index] + Hold(Below[index]))
        {
            index--;
        }

        return Steps[index];
    }

    /// <summary>Gives the strength of the street lines, which are gone before any block merges.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block spans the lines between its squares, so they fade out first.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A share from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="squarePixels">The square's size on screen.</param>
    /// <param name="distance">The camera's distance.</param>
    /// <returns>0 at <see cref="MergePixels"/> near pixels, 1 at the nearest zoom or at <see cref="FullLinePixels"/> when that comes first, and a straight line between.</returns>
    public static double LineStrength(double squarePixels, double distance)
    {
        double full = Math.Min(FullLinePixels, MergePixels * CloseEnd / CameraPose.MinDistance);
        return Math.Clamp((NearPixels(squarePixels, distance) - MergePixels) / (full - MergePixels), 0.0, 1.0);
    }

    /// <summary>Gives how much larger the lights and plumes of a step are than those of single blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Lights and plumes on a merged block keep about their size against it.</para>
    /// <para>When to use: When the lights and plumes of a step are made.</para>
    /// <para>Expected outcome: 1 for single blocks, growing up to the step of 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public static double Growth(int step) => 1.0 + (GrowthPerSquare * (Math.Min(step, LastGrowingStep) - 1));

    /// <summary>Gives the most plumes of one hex at a step, so that the amount of smoke stays about the same.</summary>
    /// <remarks>
    /// <para>Purpose: Larger plumes are fewer, so a lost district smokes about as much as before.</para>
    /// <para>When to use: When the plumes of a step are chosen.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public static int PlumesPerHex(int step) => Math.Max(1, (int)Math.Round(SmokeLook.PlumesPerHex / (Growth(step) * Growth(step)), MidpointRounding.AwayFromZero));

    /// <summary>Gives the hold of a boundary.</summary>
    private static double Hold(double boundary) => Math.Min(MostHold, HoldShare * boundary);
}
