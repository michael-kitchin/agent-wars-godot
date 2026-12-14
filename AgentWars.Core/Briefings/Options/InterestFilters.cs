using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Options;

/// <summary>The waypoint a campaign sends a unit toward.</summary>
/// <param name="Waypoint">The hex to march toward.</param>
/// <param name="Hold">True when the unit holds where it is.</param>
internal readonly record struct CampaignRole(HexCell Waypoint, bool Hold);

/// <summary>The hexes and the action that a unit's moves are cut to.</summary>
/// <param name="Hexes">The hexes.</param>
/// <param name="Action">The action name.</param>
/// <param name="EnemyOverride">The Target Units text that replaces the hex's own, or null.</param>
internal sealed record MoveChoice(List<HexCell> Hexes, string Action, string? EnemyOverride);

/// <summary>Cuts a unit's legal moves to the ones the table of this turn's options lists.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyInterestOrApproach</c> and the strike filter of <c>possibleUnitActionsBestOptionsInterest.ts</c> for the strategic map.</para>
/// <para>When to use: By <see cref="OptionRows"/>.</para>
/// <para>Expected outcome: Moves onto enemies and unclaimed cities, or else a step toward the nearest enemy or the campaign waypoint.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class InterestFilters
{
    private const int ApproachUnitsListed = 3;

    /// <summary>Chooses what a unit's moves show.</summary>
    /// <param name="index">The index of the view.</param>
    /// <param name="unit">The unit's hex.</param>
    /// <param name="legal">The legal moves, without the unit's own hex.</param>
    /// <param name="enemyCells">The hexes with a visible enemy.</param>
    /// <param name="stayPut">The hexes whose own units stay where they are.</param>
    /// <param name="campaign">The unit's campaign role, or null.</param>
    public static MoveChoice Choose(ActionIndex index, HexCell unit, List<HexCell> legal, HashSet<HexCell> enemyCells, HashSet<HexCell> stayPut, CampaignRole? campaign)
    {
        List<HexCell> interest = [.. legal.Where(cell => index.EnemyOn(cell) || KeepsCity(index, cell))];
        if (interest.Any(enemyCells.Contains))
        {
            return new MoveChoice(interest, OptionRows.MoveMelee, null);
        }

        if (campaign is { } role)
        {
            return Campaign(index, unit, legal, enemyCells, stayPut, interest, role);
        }

        HashSet<HexCell> occupied = Occupied(index, enemyCells, stayPut);
        List<HexCell> approach = Closing(unit, legal.Where(cell => !occupied.Contains(cell)), enemyCells);
        if (approach.Count > 0)
        {
            return new MoveChoice(approach, OptionRows.Approach, NearestEnemies(index, unit));
        }

        return new MoveChoice(interest, OptionRows.MoveMelee, null);
    }

    /// <summary>Tells whether an air strike on a hex is listed.</summary>
    /// <param name="index">The index of the view.</param>
    /// <param name="cell">The hex.</param>
    public static bool KeepsStrike(ActionIndex index, HexCell cell)
    {
        if (index.EnemyOn(cell))
        {
            return true;
        }

        Owner? controller = index.Control.GetValueOrDefault(cell);
        if (controller is null || controller == Owner.Of(index.Seat))
        {
            return false;
        }

        InfraCounts counts = index.Infra(cell);
        return counts.Urban > 0 || counts.Airports > 0 || counts.Seaports > 0;
    }

    private static bool KeepsCity(ActionIndex index, HexCell cell)
    {
        InfraCounts counts = index.Infra(cell);
        return index.Control.GetValueOrDefault(cell) is null && !index.FriendOn(cell) && (counts.Urban > 0 || counts.Airports > 0 || counts.Seaports > 0);
    }

    private static HashSet<HexCell> Occupied(ActionIndex index, HashSet<HexCell> enemyCells, HashSet<HexCell> stayPut)
    {
        HashSet<HexCell> occupied = [.. enemyCells];
        occupied.UnionWith(stayPut);
        return occupied;
    }

    private static MoveChoice Campaign(ActionIndex index, HexCell unit, List<HexCell> legal, HashSet<HexCell> enemyCells, HashSet<HexCell> stayPut, List<HexCell> interest, CampaignRole role)
    {
        if (role.Hold)
        {
            return new MoveChoice([], OptionRows.Advance, null);
        }

        HashSet<HexCell> occupied = Occupied(index, enemyCells, stayPut);
        List<HexCell> candidates = [.. legal.Where(cell => !occupied.Contains(cell) || cell == role.Waypoint && !enemyCells.Contains(cell))];
        List<HexCell> closing = Closing(unit, candidates, [role.Waypoint]);
        List<HexCell> grabs = [.. interest.Where(closing.Contains)];
        return grabs.Count > 0 ? new MoveChoice(grabs, OptionRows.MoveMelee, null) : new MoveChoice(closing, OptionRows.Advance, ActionIndex.Dash);
    }

    internal static List<HexCell> Closing(HexCell unit, IEnumerable<HexCell> hexes, IEnumerable<HexCell> targets)
    {
        List<HexCell> candidates = [.. hexes];
        if (candidates.Count == 0)
        {
            return [];
        }

        (List<HexCell> nearest, int distance)? found = Nearest(unit, targets);
        if (found is not { } nearest)
        {
            return [];
        }

        return [.. candidates.Where(cell => ShortestTo(cell, nearest.nearest) is int next && next < nearest.distance)];
    }

    private static (List<HexCell>, int)? Nearest(HexCell origin, IEnumerable<HexCell> cells)
    {
        int? best = null;
        List<HexCell> found = [];
        foreach (HexCell cell in cells)
        {
            if (HexRange.Distance(origin, cell) is not int distance)
            {
                continue;
            }

            if (best is null || distance < best)
            {
                best = distance;
                found = [cell];
            }
            else if (distance == best)
            {
                found.Add(cell);
            }
        }

        return best is int value && found.Count > 0 ? (found, value) : null;
    }

    private static int? ShortestTo(HexCell origin, IEnumerable<HexCell> targets)
    {
        int? best = null;
        foreach (HexCell target in targets)
        {
            if (HexRange.Distance(origin, target) is int distance && (best is null || distance < best))
            {
                best = distance;
            }
        }

        return best;
    }

    private static string NearestEnemies(ActionIndex index, HexCell from)
    {
        int? best = null;
        List<UnitId> ids = [];
        foreach ((HexCell cell, List<IndexedUnit> units) in index.EnemyUnitsByHex)
        {
            if (HexRange.Distance(from, cell) is not int distance)
            {
                continue;
            }

            if (best is null || distance < best)
            {
                best = distance;
                ids = [.. units.Select(unit => unit.Id)];
            }
            else if (distance == best)
            {
                ids.AddRange(units.Select(unit => unit.Id));
            }
        }

        if (best is null || ids.Count == 0)
        {
            return ActionIndex.Dash;
        }

        List<UnitId> listed = [.. ids.Distinct().Order()];
        string shown = string.Join(", ", listed.Take(ApproachUnitsListed));
        return listed.Count > ApproachUnitsListed ? $"{shown} +{listed.Count - ApproachUnitsListed} more" : shown;
    }
}
