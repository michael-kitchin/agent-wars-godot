using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>Works out the birth records that go beside a view.</summary>
/// <remarks>
/// <para>Purpose: A human client reads the birthplace, formation date and hired state of every unit it sees, and of every casualty that its last turn report names.</para>
/// <para>When to use: When a view is sent to a human client or an observer. Never for an AI side.</para>
/// <para>Expected outcome: One record for each unit in the view and for each casualty whose birth the host kept, for an observer of every side the casualties of every seat's report. A unit that is not in the view has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitBirths
{
    /// <summary>Lists the records for a view.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of the Bonuses tooltip, for own and other units and for casualties.</para>
    /// <para>When to use: Beside each view that goes to a human client or an observer.</para>
    /// <para>Expected outcome: Records in unit order. A casualty that is not in <paramref name="gone"/> has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="view">The view that the records go with.</param>
    /// <param name="gone">The units that the last turn removed, by their number.</param>
    /// <param name="viewer">The seat the view is for, or null for an observer of every side.</param>
    /// <param name="readsAll">Whether the viewer may read every record though it looks as a seat, as an observer does, and as anyone does once the match has ended.</param>
    public static ImmutableArray<UnitBirth> Of(GameMap map, MatchState state, MatchView view, IReadOnlyDictionary<UnitId, MatchUnit> gone, SeatId? viewer, bool readsAll = false)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(gone);
        Dictionary<UnitId, MatchUnit> known = state.Units.ToDictionary(unit => unit.Id);
        HashSet<UnitId> wanted = [.. view.Own.Units.Select(unit => unit.Id), .. view.OtherUnits.Select(unit => unit.Id)];
        foreach (TurnReport report in ReportsOf(state, view, viewer))
        {
            wanted.UnionWith(report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses).Select(loss => loss.Unit));
        }

        return
        [
            .. wanted.Order()
                .Select(id => known.GetValueOrDefault(id) ?? gone.GetValueOrDefault(id))
                .OfType<MatchUnit>()
                .Select(unit => Of(map, state, unit, viewer, known.ContainsKey(unit.Id)) with { Service = RecordOf(state, unit, known.ContainsKey(unit.Id) && MayRead(state, unit, viewer, readsAll)) }),
        ];
    }

    /// <summary>Tells whether the viewer may read a unit's record.</summary>
    /// <remarks>
    /// <para>Purpose: A record says where a unit has been, so another side's stays hidden while the match runs.</para>
    /// <para>When to use: By the birth builder.</para>
    /// <para>Expected outcome: True for an observer, for the owner and once the match has a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="viewer">The seat that looks, or none for an observer.</param>
    /// <param name="readsAll">Whether the caller already knows that the viewer may read every record.</param>
    private static bool MayRead(MatchState state, MatchUnit unit, SeatId? viewer, bool readsAll) =>
        readsAll || viewer is not { } seat || unit.Owner == Owner.Of(seat) || state.Result is not null;

    /// <summary>Gives the record that goes with a birth.</summary>
    /// <remarks>
    /// <para>Purpose: A missile has no service, and a destroyed unit's record is gone, so an empty one would claim it was Green.</para>
    /// <para>When to use: By the birth builder.</para>
    /// <para>Expected outcome: The record, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="shown">Whether the unit is alive and the viewer may read it.</param>
    private static ServiceRecord? RecordOf(MatchState state, MatchUnit unit, bool shown) =>
        shown && unit.Type != UnitType.Missile ? ServiceLookup.Of(state, unit.Id) : null;

    /// <summary>Lists the last turn reports whose casualties the records may name.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's view carries that seat's last report. The view of every side has no report, because it has no seat, so its observer reads every seat's report and needs the casualties of all of them.</para>
    /// <para>When to use: By the public builder, once for each view.</para>
    /// <para>Expected outcome: The report of the view, or for a viewer of every side the last report of each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="view">The view that the records go with.</param>
    /// <param name="viewer">The seat the view is for, or null for an observer of every side.</param>
    private static IEnumerable<TurnReport> ReportsOf(MatchState state, MatchView view, SeatId? viewer) =>
        view.Own.LastTurn is { } report ? [report] : viewer is null ? state.Seats.Select(seat => seat.LastTurn).OfType<TurnReport>() : [];

    /// <summary>Builds the birth record of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Joins where the unit was formed with its formation turn, its mercenary mark, whether it is for hire and whether its place has advanced tech.</para>
    /// <para>When to use: By the public builder, once for each unit the view names.</para>
    /// <para>Expected outcome: A record for the unit that the viewer may see.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit, alive or lost.</param>
    /// <param name="viewer">The seat that looks, or none for an observer.</param>
    /// <param name="alive">Whether the unit is still in the match.</param>
    private static UnitBirth Of(GameMap map, MatchState state, MatchUnit unit, SeatId? viewer, bool alive)
    {
        UnitOrigin origin = unit.Origin;
        return new UnitBirth(unit.Id, origin.StrategicCell, origin.Terrain, UnitBonusFields.BirthPlace(origin), unit.FormedTurn)
        {
            OriginCode = origin.SubdivisionCode ?? origin.CountryCode,
            IsMercenary = unit.IsMercenary && MercenaryPrices.IsHireable(unit.Type),
            ForHire = alive && OfferedForRehire(state, unit, viewer),
            Advanced = TechRules.IsAdvanced(map, origin.StrategicCell),
        };
    }

    /// <summary>Tells whether a neutral mercenary is up for hire to the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's rule that an idle neutral mercenary with nothing aboard, and not sitting in a fortified hex held by someone else, can be hired.</para>
    /// <para>When to use: By the birth builder for a unit that is still alive.</para>
    /// <para>Expected outcome: True when the viewer could hire the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit to test.</param>
    /// <param name="viewer">The seat that looks, or none for an observer.</param>
    private static bool OfferedForRehire(MatchState state, MatchUnit unit, SeatId? viewer) =>
        unit.Owner == Owner.Neutral
        && MercenaryPrices.IsHireable(unit.Type)
        && unit.Carrier is null
        && !state.Units.Any(other => other.Carrier == unit.Id)
        && !(Fortifications.FortifiedCount(state, unit.Cell) > 0 && state.Control.GetValueOrDefault(unit.Cell) != (viewer is { } own ? Owner.Of(own) : null));
}
