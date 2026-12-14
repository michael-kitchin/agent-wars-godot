using System.Collections.Frozen;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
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

    /// <summary>Takes a view.</summary>
    /// <remarks>
    /// <para>Purpose: Indexes the own units.</para>
    /// <para>When to use: Whenever a view is shown.</para>
    /// <para>Expected outcome: A set of tips.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or view.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    public UnitBonusTips(GameMap map, MatchView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        _map = map;
        _view = view;
        _own = view.Own.Units.ToFrozenDictionary(unit => unit.Id);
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
        if (!_own.TryGetValue(unit, out OwnUnit? own) || own.BirthCell is null)
        {
            return null;
        }

        MatchBonuses bonuses = _view.Settings.Bonuses;
        bool advanced = TechRules.IsAdvanced(_map, own.BirthCell);
        var birth = new UnitBirth(own.BirthPlace, own.OriginCode, own.BirthTerrain, WeatherRules.TagsFor(_map, own.BirthCell), bonuses.Tech == BonusLevel.Off ? null : advanced);
        string? mercenary = own.IsMercenary && unit.Type is UnitType.Infantry or UnitType.Armor or UnitType.Naval or UnitType.Air
            ? string.Create(CultureInfo.InvariantCulture, $"¤{MercenaryPrices.Upkeep(unit.Type, bonuses.Tech != BonusLevel.Off && advanced):N0}/turn")
            : null;
        string formed = GameDateLabel.ForTurn(_map.Profile.Id, own.FormedTurn, bonuses.StartMonth);
        return BonusesTip.Describe(birth, bonuses, new UnitIdentity(UnitLabels.Of(unit), formed, mercenary));
    }
}
