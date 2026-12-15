using System.Collections.Frozen;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tooltips;

/// <summary>The Bonuses tips of the units in one view.</summary>
/// <remarks>
/// <para>Purpose: Joins <see cref="BonusesTip"/> to a view. The view tells the birthplace of the viewer's own units only, so only those have a tip. A unit of another side, and a marker of a unit that was last seen earlier, have none, as the reference's last-seen markers have none.</para>
/// <para>When to use: Make one for each view and ask it when the pointer rests on a flag or a single coin.</para>
/// <para>Expected outcome: A tip for an own unit, and null for any other unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitBonusTips
{
    /// <summary>The map.</summary>
    private readonly GameMap _map;

    /// <summary>The view.</summary>
    private readonly MatchView _view;

    /// <summary>The viewer's own units by id.</summary>
    private readonly FrozenDictionary<UnitId, OwnUnit> _own;

    /// <summary>The birth records the host sent with the view, by unit.</summary>
    private readonly FrozenDictionary<UnitId, UnitBirth> _births;

    /// <summary>Takes a view.</summary>
    /// <remarks>
    /// <para>Purpose: Indexes the own units.</para>
    /// <para>When to use: Whenever a view is shown.</para>
    /// <para>Expected outcome: A set of tips.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or view.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="births">The birth records of the units in the view, or none, when only the view's own units can be described.</param>
    public UnitBonusTips(GameMap map, MatchView view, System.Collections.Immutable.ImmutableArray<UnitBirth> births = default)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        _map = map;
        _view = view;
        _own = view.Own.Units.ToFrozenDictionary(unit => unit.Id);
        _births = births.IsDefaultOrEmpty ? FrozenDictionary<UnitId, UnitBirth>.Empty : births.ToFrozenDictionary(birth => birth.Unit);
    }

    /// <summary>Describes a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The tip of a unit's flag or coin.</para>
    /// <para>When to use: At show time.</para>
    /// <para>Expected outcome: The tip, or null for a unit that is not the viewer's or has no known birth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public TipText? For(UnitId unit)
    {
        if (_births.TryGetValue(unit, out UnitBirth? record))
        {
            return Describe(record);
        }

        if (!_own.TryGetValue(unit, out OwnUnit? own) || own.BirthCell is null)
        {
            return null;
        }

        MatchBonuses bonuses = _view.Settings.Bonuses;
        bool advanced = TechRules.IsAdvanced(_map, own.BirthCell);
        var birth = new BirthFacts(own.BirthPlace, own.OriginCode, own.BirthTerrain, WeatherRules.TagsFor(_map, own.BirthCell), bonuses.Tech == BonusLevel.Off ? null : advanced);
        string? mercenary = own.IsMercenary && unit.Type is UnitType.Infantry or UnitType.Armor or UnitType.Naval or UnitType.Air
            ? string.Create(CultureInfo.InvariantCulture, $"¤{MercenaryPrices.Upkeep(unit.Type, bonuses.Tech != BonusLevel.Off && advanced):N0}/turn")
            : null;
        string formed = GameDateLabel.ForTurn(_map.Profile.Id, own.FormedTurn, bonuses.StartMonth);
        return BonusesTip.Describe(birth, bonuses, new UnitIdentity(UnitLabels.Of(unit), formed, mercenary));
    }

    /// <summary>Describes a unit from the host's birth record.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's tooltip is the same for every unit, so an enemy's formation date, hired state and birth bonuses read like one's own.</para>
    /// <para>When to use: For a unit, or a casualty, that the host sent a record for.</para>
    /// <para>Expected outcome: The tip. The Mercenary row shows the upkeep for the viewer's own mercenary, the owner's name for another side's, and "For Hire" for a Neutral unit that may be hired again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    private TipText? Describe(UnitBirth record)
    {
        MatchBonuses bonuses = _view.Settings.Bonuses;
        bool tech = bonuses.Tech != BonusLevel.Off;
        var birth = new BirthFacts(record.Place, record.OriginCode, record.Terrain, WeatherRules.TagsFor(_map, record.Cell), tech ? record.Advanced : null);
        string? mercenary = MercenaryText(record, tech);
        string formed = GameDateLabel.ForTurn(_map.Profile.Id, record.FormedTurn, bonuses.StartMonth);
        return BonusesTip.Describe(birth, bonuses, new UnitIdentity(UnitLabels.Of(record.Unit), formed, mercenary));
    }

    private string? MercenaryText(UnitBirth record, bool tech)
    {
        if (record.IsMercenary && _own.ContainsKey(record.Unit))
        {
            return string.Create(CultureInfo.InvariantCulture, $"¤{MercenaryPrices.Upkeep(record.Unit.Type, tech && record.Advanced):N0}/turn");
        }

        if (record.IsMercenary && _view.OtherUnits.FirstOrDefault(other => other.Id == record.Unit) is { } seen && seen.Owner != Owner.Neutral)
        {
            return SideNames.Of(_map, _view, seen.Owner);
        }

        return record.ForHire ? "For Hire" : null;
    }
}
