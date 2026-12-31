using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Surface;

/// <summary>Works out what to make for the units before the first view arrives.</summary>
/// <remarks>
/// <para>Purpose: The first view makes one node for each pile, which showed as a slow first frame. Making the nodes while the loading screen still covers the map moves that cost out of sight. A pool that is too small is filled by the first view as before, and one that is too large only holds hidden nodes.</para>
/// <para>When to use: When the unit layer is warmed up.</para>
/// <para>Expected outcome: The first board's pile count plus 16, or 64 when it is not known yet, and the colors of Neutral and every seat.</para>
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

    /// <summary>Gives the colors to make coin materials for.</summary>
    /// <remarks>
    /// <para>Purpose: A match's coins come in Neutral's color and each seat's.</para>
    /// <para>When to use: By the map's warm-up.</para>
    /// <para>Expected outcome: Neutral's map color, then one for each seat from 1 to <paramref name="sides"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The most sides the match may have.</param>
    public static IReadOnlyList<RgbColor> Colors(int sides)
    {
        List<RgbColor> colors = [SeatPalettes.Of(Owner.Neutral).Map];
        for (int seat = 1; seat <= sides; seat++)
        {
            colors.Add(SeatPalettes.Of(Owner.Of(new SeatId(seat))).Map);
        }

        return colors;
    }
}
