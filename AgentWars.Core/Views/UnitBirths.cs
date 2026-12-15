using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>Works out the birth records that go beside a view.</summary>
/// <remarks>
/// <para>Purpose: A human client reads the birthplace, formation date and hired state of every unit it sees, and of every casualty that its last turn report names.</para>
/// <para>When to use: When a view is sent to a human client or an observer. Never for an AI side.</para>
/// <para>Expected outcome: One record for each unit in the view and for each casualty whose birth the host kept. A unit that is not in the view has none.</para>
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
    public static ImmutableArray<UnitBirth> Of(GameMap map, MatchState state, MatchView view, IReadOnlyDictionary<UnitId, MatchUnit> gone, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(gone);
        Dictionary<UnitId, MatchUnit> known = state.Units.ToDictionary(unit => unit.Id);
        HashSet<UnitId> wanted = [.. view.Own.Units.Select(unit => unit.Id), .. view.OtherUnits.Select(unit => unit.Id)];
        if (view.Own.LastTurn is { } report)
        {
            wanted.UnionWith(report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses).Select(loss => loss.Unit));
        }

        return
        [
            .. wanted.Order()
                .Select(id => known.GetValueOrDefault(id) ?? gone.GetValueOrDefault(id))
                .OfType<MatchUnit>()
                .Select(unit => Of(map, state, unit, viewer, known.ContainsKey(unit.Id))),
        ];
    }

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

    private static bool OfferedForRehire(MatchState state, MatchUnit unit, SeatId? viewer) =>
        unit.Owner == Owner.Neutral
        && MercenaryPrices.IsHireable(unit.Type)
        && unit.Carrier is null
        && !state.Units.Any(other => other.Carrier == unit.Id)
        && !(Fortifications.FortifiedCount(state, unit.Cell) > 0 && state.Control.GetValueOrDefault(unit.Cell) != (viewer is { } own ? Owner.Of(own) : null));
}
