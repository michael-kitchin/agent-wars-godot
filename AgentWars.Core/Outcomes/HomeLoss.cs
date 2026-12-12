using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>Measures how much of a home a seat has lost or holds.</summary>
/// <remarks>
/// <para>Purpose: Counts the original urban cells and hexes of a home by who controls them. A hex that nobody controls has no entry and is not lost.</para>
/// <para>When to use: By the end of turn rules and the knockout credit.</para>
/// <para>Expected outcome: Progress values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HomeLoss
{
    /// <summary>The tolerance that keeps a share of an exact count from rounding up.</summary>
    /// <remarks>
    /// <para>Purpose: The reference subtracts it before it rounds up.</para>
    /// <para>When to use: By <see cref="Needed"/>.</para>
    /// <para>Expected outcome: 1e-9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double RoundingTolerance = 1e-9;

    /// <summary>Measures the loss of a home.</summary>
    /// <remarks>
    /// <para>Purpose: A hex is lost when another seat or Neutral controls it. Needed cells are the share of the total, rounded up. Without a share, or with no urban cells at the start, the home is lost only when every hex is.</para>
    /// <para>When to use: At the end of each turn for each active seat.</para>
    /// <para>Expected outcome: The progress. An empty home is never lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="homeHexes">The hexes of the home.</param>
    /// <param name="owner">The seat that owns the home.</param>
    /// <param name="control">Who controls each hex.</param>
    /// <param name="originalUrbanCells">The urban cells that a hex had when the map was made.</param>
    /// <param name="share">The share of the urban cells whose loss loses the home, or null.</param>
    public static HomeLossProgress Loss(ImmutableArray<HexCell> homeHexes, SeatId owner, IReadOnlyDictionary<HexCell, Owner> control, Func<HexCell, int> originalUrbanCells, double? share)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(originalUrbanCells);
        GameLog.Debug("Measuring the loss of the home of {0} over {1} hexes", owner, homeHexes.Length);
        if (homeHexes.IsDefaultOrEmpty)
        {
            return new HomeLossProgress
            {
                LostUrbanCells = 0,
                TotalUrbanCells = 0,
                NeededUrbanCells = 0,
                LostHexes = 0,
                TotalHexes = 0,
                EveryHexRule = true,
                HomeLost = false,
            };
        }

        Owner ownerValue = Owner.Of(owner);
        (int lostCells, int totalCells, int lostHexes) = Count(homeHexes, control, originalUrbanCells, held => held != ownerValue);
        int? needed = Needed(share, totalCells);
        return new HomeLossProgress
        {
            LostUrbanCells = lostCells,
            TotalUrbanCells = totalCells,
            NeededUrbanCells = needed ?? 0,
            LostHexes = lostHexes,
            TotalHexes = homeHexes.Length,
            EveryHexRule = needed is null,
            HomeLost = needed is { } enough ? lostCells >= enough : lostHexes == homeHexes.Length,
        };
    }

    /// <summary>Measures how much of a home one seat controls.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the original urban cells in the home hexes that the seat controls.</para>
    /// <para>When to use: At the end of each turn, to credit a knockout.</para>
    /// <para>Expected outcome: The progress. An empty home has none and is never won.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="homeHexes">The hexes of the home.</param>
    /// <param name="controller">The seat whose control is counted.</param>
    /// <param name="control">Who controls each hex.</param>
    /// <param name="originalUrbanCells">The urban cells that a hex had when the map was made.</param>
    /// <param name="share">The share of the urban cells that wins the home, or null.</param>
    public static HomeControlProgress Control(ImmutableArray<HexCell> homeHexes, SeatId controller, IReadOnlyDictionary<HexCell, Owner> control, Func<HexCell, int> originalUrbanCells, double? share)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(originalUrbanCells);
        GameLog.Debug("Measuring the control of {0} over {1} home hexes", controller, homeHexes.Length);
        if (homeHexes.IsDefaultOrEmpty)
        {
            return new HomeControlProgress(0, 0, 0, false);
        }

        Owner controllerValue = Owner.Of(controller);
        (int heldCells, int totalCells, int heldHexes) = Count(homeHexes, control, originalUrbanCells, held => held == controllerValue);
        int? needed = Needed(share, totalCells);
        return new HomeControlProgress(heldCells, totalCells, needed ?? 0, needed is { } enough ? heldCells >= enough : heldHexes == homeHexes.Length);
    }

    /// <summary>Counts the cells and hexes of a home that a test matches.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the original urban cells of every hex and of the hexes whose control entry matches. A hex with no entry never matches.</para>
    /// <para>When to use: By <see cref="Loss"/> and <see cref="Control"/>.</para>
    /// <para>Expected outcome: The matched cells, the total cells and the matched hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="homeHexes">The hexes of the home.</param>
    /// <param name="control">Who controls each hex.</param>
    /// <param name="originalUrbanCells">The urban cells that a hex had when the map was made.</param>
    /// <param name="matches">Tells whether a controller counts.</param>
    private static (int MatchedCells, int TotalCells, int MatchedHexes) Count(ImmutableArray<HexCell> homeHexes, IReadOnlyDictionary<HexCell, Owner> control, Func<HexCell, int> originalUrbanCells, Func<Owner, bool> matches)
    {
        int matchedCells = 0;
        int totalCells = 0;
        int matchedHexes = 0;
        foreach (HexCell hex in homeHexes)
        {
            int cells = originalUrbanCells(hex);
            totalCells += cells;
            if (control.TryGetValue(hex, out Owner held) && matches(held))
            {
                matchedCells += cells;
                matchedHexes++;
            }
        }

        return (matchedCells, totalCells, matchedHexes);
    }

    /// <summary>Gives the number of cells that a share needs.</summary>
    /// <remarks>
    /// <para>Purpose: The share of the total, rounded up after taking off a tiny tolerance. Without a share or any urban cells, the every hex rule applies instead.</para>
    /// <para>When to use: By <see cref="Loss"/> and <see cref="Control"/>.</para>
    /// <para>Expected outcome: The number of cells, or null under the every hex rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="share">The share, or null.</param>
    /// <param name="totalCells">The total urban cells.</param>
    private static int? Needed(double? share, int totalCells) =>
        share is { } part && totalCells != 0 ? (int)Math.Ceiling((part * totalCells) - RoundingTolerance) : null;
}
