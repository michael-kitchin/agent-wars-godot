using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Mercenaries;

/// <summary>One hex where the seat can raise mercenaries this turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RaiseOptionRow</c>.</para>
/// <para>When to use: Built by <see cref="RaiseOptionRows.For"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="CapacityLeft">The unit cost the hex can still raise this turn.</param>
/// <param name="Resumes">True when a raise there restarts a queue that waits for an occupier.</param>
/// <param name="Options">The unit types that fit the capacity left.</param>
public sealed record RaiseOptionRow(HexCell Cell, int CapacityLeft, bool Resumes, ImmutableArray<RaiseOption> Options);

/// <summary>Lists and orders the hexes where mercenaries can be raised.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>listRaiseOptionRows</c>, <c>raiseOptionRowsForSeat</c>, <c>listOccupationPausedHexes</c> and the distance rules they sort by.</para>
/// <para>When to use: By the Raise Options table and the raise attention bullet.</para>
/// <para>Expected outcome: Rows ordered by the paused queues they restart, the distance to the campaign target, the distance to the seat's own units and the hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RaiseOptionRows
{
    /// <summary>Lists the rows of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Every explored hex that is not blocked and has a raise option left after the orders already taken.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The ordered rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="campaignTarget">The campaign's target hex, or null.</param>
    public static IReadOnlyList<RaiseOptionRow> For(ConsultWorkspace workspace, HexCell? campaignTarget)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameMap map = workspace.Map;
        MatchState state = workspace.State;
        SeatId seat = workspace.Seat;
        SeatPerspective view = workspace.View.Perspective;
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        HashSet<HexCell> paused = OccupationPaused(state, seat);
        List<RaiseOptionRow> rows = [];
        foreach (HexCell cell in view.Explored)
        {
            HexHire? hire = HireRules.Evaluate(map, state, seat, cell, view);
            if (hire is null || hire.Blocked is not null || (hire.RaiseOptions.IsEmpty && hire.Rehires.IsEmpty))
            {
                continue;
            }

            int used = own.HireOrders.Where(order => order.Kind == HireKind.Raise && order.Cell == cell).Sum(order => BuildRules.UnitCost(map.Profile.Rules, state.Settings, order.Type) * order.Count);
            int left = Math.Max(0, hire.Capacity - used);
            ImmutableArray<RaiseOption> options = [.. hire.RaiseOptions.Where(option => option.UnitCost <= left)];
            if (!options.IsEmpty)
            {
                rows.Add(new RaiseOptionRow(cell, left, paused.Contains(cell), options));
            }
        }

        List<HexCell> ownCells = [.. state.Units.Where(unit => unit.Owner == Owner.Of(seat)).Select(unit => unit.Cell)];
        return [.. rows
            .OrderByDescending(row => row.Resumes)
            .ThenBy(row => TargetDistance(row.Cell, campaignTarget), Comparer<double>.Create(CompareTarget))
            .ThenBy(row => NearestOwn(row.Cell, ownCells))
            .ThenBy(row => row.Cell.ToString(), StringComparer.Ordinal)];
    }

    /// <summary>Lists the controlled city hexes where a queue waits for an occupier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listOccupationPausedHexes</c>: controlled hexes with city cells that are not home, hold no unit of the seat and have no fortification.</para>
    /// <para>When to use: By <see cref="For"/> and the treasury forecast.</para>
    /// <para>Expected outcome: The hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static HashSet<HexCell> OccupationPaused(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        Owner own = Owner.Of(seat);
        return [.. state.Control.Where(pair => pair.Value == own && state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells > 0 && !BuildRules.IsBuildable(state, seat, pair.Key)).Select(pair => pair.Key)];
    }

    /// <summary>Measures the distance to the nearest unit of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>nearest</c>: the smallest hop distance with the path fallback, or infinity when no unit can be measured.</para>
    /// <para>When to use: By the sorting and by the rehire table.</para>
    /// <para>Expected outcome: The distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="ownCells">The hexes of the seat's units.</param>
    public static double NearestOwn(HexCell cell, IReadOnlyList<HexCell> ownCells)
    {
        ArgumentNullException.ThrowIfNull(ownCells);
        double best = double.PositiveInfinity;
        foreach (HexCell origin in ownCells)
        {
            if (HexRange.Distance(origin, cell) is { } distance && distance < best)
            {
                best = distance;
            }
        }

        return best;
    }

    /// <summary>Compares two distances the way the reference's chained comparators do.</summary>
    /// <remarks>
    /// <para>Purpose: A difference of two infinite distances is not a number in JavaScript and counts as a tie.</para>
    /// <para>When to use: By the sorting of the rehire candidates.</para>
    /// <para>Expected outcome: Negative, zero or positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first distance.</param>
    /// <param name="right">The second distance.</param>
    public static int CompareOwn(double left, double right) => double.IsInfinity(left) && double.IsInfinity(right) ? 0 : left.CompareTo(right);

    /// <summary>Gives the distance from a raise hex to the campaign target.</summary>
    /// <remarks>
    /// <para>Purpose: Provides a sort key where a missing target or a hex with no line to it can be told apart.</para>
    /// <para>When to use: By the sort of the raise rows.</para>
    /// <para>Expected outcome: The distance in hexes, or -1 when there is no target or no line to it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The raise hex.</param>
    /// <param name="target">The campaign target, or null.</param>
    private static double TargetDistance(HexCell cell, HexCell? target) => target is { } goal && HexRange.Distance(cell, goal) is { } distance ? distance : -1;

    /// <summary>Compares two target distances so that -1 sorts last.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the hexes with no distance after those that have one, and orders the rest nearest first.</para>
    /// <para>When to use: As the comparer of the target distance sort.</para>
    /// <para>Expected outcome: Negative, zero or positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first distance.</param>
    /// <param name="right">The second distance.</param>
    private static int CompareTarget(double left, double right) => left == right ? 0 : left < 0 ? 1 : right < 0 ? -1 : left.CompareTo(right);
}
