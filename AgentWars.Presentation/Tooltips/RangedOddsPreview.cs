using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Works out the odds and the opponents of a legal ranged aim.</summary>
/// <remarks>
/// <para>Purpose: Ports the main-process half of <c>previewRangedTargetOdds</c> and <c>defenderIdsOnHoveredCell</c>. The odds come from the same estimate that the commanders' tools use, on the units that the viewer's state holds, so a unit that the seat cannot see changes neither the odds nor the list.</para>
/// <para>When to use: When the pointer rests on a hex under a legal ranged aim.</para>
/// <para>Expected outcome: The odds and the opponent lines, or nothing when no defender can be counted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangedOddsPreview
{
    /// <summary>Previews a ranged aim.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the other sides' units on the hex, estimates the shot against them and names them. Neutral's units count and are left off the lines. Cargo that sits in a carrier does not count.</para>
    /// <para>When to use: After the planner accepted the aim for every shooter.</para>
    /// <para>Expected outcome: The input of the effects tip with the odds and the roster set, or the input unchanged when no defender is counted.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state of the seat.</param>
    /// <param name="seat">The seat that plans.</param>
    /// <param name="attackers">The shooters.</param>
    /// <param name="target">The target hex.</param>
    public static (RangedTargetOdds? Odds, ImmutableArray<ImmutableArray<TipRun>> Roster) Of(GameMap map, MatchState state, SeatId seat, IEnumerable<UnitId> attackers, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(attackers);
        ImmutableArray<MatchUnit> here = [.. state.Units.Where(unit => unit.Cell == target && unit.Owner != Owner.Of(seat) && unit.Carrier is null)];
        if (here.IsEmpty)
        {
            return (null, []);
        }

        var workspace = new ConsultWorkspace(map, state, seat);
        RangedTargetOdds? odds = BestOptionsOdds.Preview(workspace, attackers.Select(id => id.ToString()), here.Select(unit => unit.Id.ToString()), target);
        if (odds is null)
        {
            return (null, []);
        }

        IReadOnlyDictionary<UnitId, string> names = UnitDisplayNames.Lookup(state.Units);
        HashSet<string> counted = [.. odds.CountedDefenderIds];
        IEnumerable<RosterUnit> defenders = here
            .Where(unit => counted.Contains(unit.Id.ToString()))
            .Select(unit => new RosterUnit(new LossUnit(unit.Id.ToString(), unit.Id.Type, names.GetValueOrDefault(unit.Id) ?? unit.Id.ToString()), unit.Owner, unit.Origin.SubdivisionCode ?? unit.Origin.CountryCode));
        IEnumerable<RosterSeat> seats = state.Seats.Select(candidate => new RosterSeat(candidate.Id, SideNames.Of(map, candidate)));
        return (odds, RangedRoster.Lines(defenders, seats, seat));
    }
}
