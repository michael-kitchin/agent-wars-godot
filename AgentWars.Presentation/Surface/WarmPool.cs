namespace AgentWars.Presentation.Surface;

/// <summary>Works out how many coin stacks to make before the first view arrives.</summary>
/// <remarks>
/// <para>Purpose: The first view makes one node for each pile, which showed as a slow first frame. Making the nodes while the loading screen still covers the map moves that cost out of sight. A pool that is too small is filled by the first view as before, and one that is too large only holds hidden nodes.</para>
/// <para>When to use: When the unit layer is warmed up.</para>
/// <para>Expected outcome: The first board's pile count plus 16, or 64 when it is not known yet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WarmPool
{
    /// <summary>The stacks made when the first board is not known.</summary>
    public const int Unknown = 64;

    /// <summary>The stacks made beyond the first board's piles.</summary>
    public const int Spare = 16;

    /// <summary>Gives the number of stacks to make.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the warm-up.</para>
    /// <para>When to use: By the unit layer's warm-up.</para>
    /// <para>Expected outcome: At least <see cref="Spare"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="firstBoardPiles">The piles of the first board, or null when it is not known.</param>
    public static int Stacks(int? firstBoardPiles) => firstBoardPiles is { } piles ? Math.Max(0, piles) + Spare : Unknown;
}
