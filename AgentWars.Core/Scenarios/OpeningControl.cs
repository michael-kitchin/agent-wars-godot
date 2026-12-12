using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Scenarios;

/// <summary>Decides who controls which hex when a match starts.</summary>
/// <remarks>
/// <para>Purpose: A hex whose ground and sea units belong to one seat goes to that seat, and then every home hex that belongs to exactly one seat's home goes to that seat.</para>
/// <para>When to use: By <c>MatchSetup.Create</c>.</para>
/// <para>Expected outcome: A sorted map from hex to owner, without entries for hexes that nobody controls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpeningControl
{
    /// <summary>Builds the opening control.</summary>
    /// <remarks>
    /// <para>Purpose: First from the occupation by infantry, armor and naval units, where air does not count, and then from the homes, which replace the first answer. A hex in two homes keeps the first answer.</para>
    /// <para>When to use: Once when a match is created.</para>
    /// <para>Expected outcome: The control map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats.</param>
    /// <param name="units">The opening units.</param>
    public static ImmutableSortedDictionary<HexCell, Owner> Build(ImmutableArray<MatchSeat> seats, ImmutableArray<MatchUnit> units)
    {
        GameLog.Debug("Deciding the opening control of {0} seats", seats.Length);
        ImmutableSortedDictionary<HexCell, Owner>.Builder control = ImmutableSortedDictionary.CreateBuilder<HexCell, Owner>();
        foreach (IGrouping<HexCell, MatchUnit> group in units.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor or UnitType.Naval).GroupBy(unit => unit.Cell))
        {
            SeatId?[] owners = [.. group.Select(unit => unit.Owner.Seat).Distinct()];
            if (owners is [{ } sole])
            {
                control[group.Key] = Owner.Of(sole);
            }
        }

        foreach (IGrouping<HexCell, MatchSeat> group in seats.SelectMany(seat => seat.Home.Hexes.Select(cell => (cell, seat))).GroupBy(pair => pair.cell, pair => pair.seat))
        {
            if (group.Count() == 1)
            {
                control[group.Key] = Owner.Of(group.First().Id);
            }
        }

        return control.ToImmutable();
    }
}
