using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tooltips;

/// <summary>The Bonuses tips of the units in one view.</summary>
/// <remarks>
/// <para>Purpose: Joins <see cref="BonusesTip"/> to a view. The viewer's own units have a tip from the view, and a unit of another side that the viewer sees has one from the birth records the host sends. A marker of a unit that was last seen earlier has none, as the reference's last-seen markers have none.</para>
/// <para>When to use: Make one for each view and ask it when the pointer rests on a flag or a single coin.</para>
/// <para>Expected outcome: A tip for an own unit or a seen unit with a birth record, and null for any other unit.</para>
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
    public TipText? For(UnitId unit) => FactsFor(unit) is { } facts ? BonusesTip.Describe(facts.Birth, _view.Settings.Bonuses, facts.Identity with { Strength = StrengthOf(unit) }) : null;

    /// <summary>The bonus icons of a unit, empty when the seat has no birth record of it (<see cref="BonusesTip.Icons"/>).</summary>
    /// <param name="unit">The unit.</param>
    public System.Collections.Immutable.ImmutableArray<TipIcon> IconsFor(UnitId unit) => BonusesTip.Icons(FactsFor(unit)?.Birth, _view.Settings.Bonuses);

    /// <summary>Gives the facts that a unit's tip is made of.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's hex tip writes the Bonuses of a single sub-unit from its parent's identity and birth.</para>
    /// <para>When to use: At show time, for a unit that may have a birth record or be the viewer's own.</para>
    /// <para>Expected outcome: The identity and the birth facts, or null for a unit with no known birth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public (UnitIdentity Identity, BirthFacts Birth)? FactsFor(UnitId unit)
    {
        if (_births.TryGetValue(unit, out UnitBirth? record))
        {
            return Facts(record);
        }

        if (!_own.TryGetValue(unit, out OwnUnit? own) || own.BirthCell is null)
        {
            return null;
        }

        MatchBonuses bonuses = _view.Settings.Bonuses;
        bool advanced = TechRules.IsAdvanced(_map, own.BirthCell);
        var birth = new BirthFacts(own.BirthPlace, own.OriginCode, own.BirthTerrain, WeatherRules.TagsFor(_map, own.BirthCell), bonuses.Tech == BonusLevel.Off ? null : advanced);
        string? mercenary = own.IsMercenary && MercenaryPrices.IsHireable(unit.Type)
            ? string.Create(CultureInfo.InvariantCulture, $"¤{MercenaryPrices.Upkeep(_view.Settings, unit.Type, bonuses.Tech != BonusLevel.Off && advanced)}/turn")
            : null;
        string formed = GameDateLabel.ForTurn(_map.Profile.Id, own.FormedTurn, bonuses.StartMonth);
        var identity = new UnitIdentity(UnitLabels.Of(unit), formed, mercenary)
        {
            Service = ServiceOf(unit, own.Service, own.FormedTurn, own.BirthCell.Value, own.IsMercenary),
        };
        return (identity, birth);
    }

    /// <summary>Gives the facts that a battle sub-unit's tip is made of, which are its parent's.</summary>
    /// <remarks>
    /// <para>Purpose: Every tip of a battle (a piece's, a hex's, a row's) asks for the same pair.</para>
    /// <para>When to use: As the identity source of the tips of <c>BattleHexTooltip</c>.</para>
    /// <para>Expected outcome: The parent's identity and birth facts, or two nulls for a parent with no known birth.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null sub-unit.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    public (UnitIdentity? Identity, BirthFacts? Birth) FactsForSubUnit(SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return FactsFor(unit.Parent) is { } facts ? (facts.Identity, facts.Birth) : (null, null);
    }

    /// <summary>The strength line of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's own damaged unit also names what a repair costs on this map.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: Null with step losses off and for a unit the view does not hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private StrengthLine? StrengthOf(UnitId unit)
    {
        if (_own.TryGetValue(unit, out OwnUnit? own))
        {
            int? price = own.StepsLost == 0 ? null : RankBenefits.RepairPrice(_map.Profile.Rules, _view.Settings, unit.Type, own.Service ?? ServiceRecord.Empty);
            return LineOf(unit, own.StepsLost, price);
        }

        return _view.OtherUnits.FirstOrDefault(other => other.Id == unit) is { } seen ? LineOf(unit, seen.StepsLost, null) : null;
    }

    /// <summary>Makes a strength line from a unit's steps lost.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's units and others' read the same numbers and mark.</para>
    /// <para>When to use: By <see cref="StrengthOf"/>.</para>
    /// <para>Expected outcome: Null with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="stepsLost">The steps lost.</param>
    /// <param name="price">The repair price, or null.</param>
    private StrengthLine? LineOf(UnitId unit, int stepsLost, int? price) =>
        StrengthText.Of(_view.Settings, unit.Type, stepsLost) is { } numbers ? new StrengthLine(numbers, DamageMarks.Of(_view.Settings, unit.Type, stepsLost), price) : null;

    /// <summary>Describes a unit from the host's birth record.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's tooltip is the same for every unit, so an enemy's formation date, hired state and birth bonuses read like one's own.</para>
    /// <para>When to use: For a unit, or a casualty, that the host sent a record for.</para>
    /// <para>Expected outcome: The tip. The Mercenary row shows the upkeep for the viewer's own mercenary, the owner's name for another side's, and "For Hire" for a Neutral unit that may be hired again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The record.</param>
    private (UnitIdentity Identity, BirthFacts Birth) Facts(UnitBirth record)
    {
        MatchBonuses bonuses = _view.Settings.Bonuses;
        bool tech = bonuses.Tech != BonusLevel.Off;
        var birth = new BirthFacts(record.Place, record.OriginCode, record.Terrain, WeatherRules.TagsFor(_map, record.Cell), tech ? record.Advanced : null);
        string? mercenary = MercenaryText(record, tech);
        string formed = GameDateLabel.ForTurn(_map.Profile.Id, record.FormedTurn, bonuses.StartMonth);
        var identity = new UnitIdentity(UnitLabels.Of(record.Unit), formed, mercenary)
        {
            Service = ServiceOf(record.Unit, record.Service, record.FormedTurn, record.Cell, record.IsMercenary),
        };
        return (identity, birth);
    }

    /// <summary>Writes a unit's Service section.</summary>
    /// <remarks>
    /// <para>Purpose: A record is absent for a unit whose service the viewer may not read.</para>
    /// <para>When to use: While the unit's identity is made.</para>
    /// <para>Expected outcome: The lines, or empty with no record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="record">The unit's record, or null when the viewer may not read it.</param>
    /// <param name="formedTurn">The turn the unit was formed.</param>
    /// <param name="birthCell">The cell the unit was formed or hired in.</param>
    /// <param name="mercenary">Whether the unit was hired as a mercenary.</param>
    private ImmutableArray<ImmutableArray<TipRun>> ServiceOf(UnitId unit, ServiceRecord? record, int formedTurn, HexCell birthCell, bool mercenary)
    {
        if (record is null)
        {
            return [];
        }

        Owner owner = _own.ContainsKey(unit) ? Owner.Of(_view.Seat) : _view.OtherUnits.FirstOrDefault(other => other.Id == unit)?.Owner ?? Owner.Neutral;
        return ServiceSection.Lines(new ServiceFacts
        {
            Map = _map,
            Settings = _view.Settings,
            Type = unit.Type,
            Record = record,
            Owner = owner,
            TurnsServed = Math.Max(0, _view.TurnNumber - formedTurn),
            BirthCell = birthCell,
            IsMercenary = mercenary && MercenaryPrices.IsHireable(unit.Type),
        });
    }

    /// <summary>Writes the mercenary line of a unit's tip.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the upkeep of an own mercenary, the side of another's, or "For Hire".</para>
    /// <para>When to use: By the tip builder.</para>
    /// <para>Expected outcome: The text, or null when the unit is not a mercenary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The unit's birth record.</param>
    /// <param name="tech">Whether tech bonuses are on.</param>
    private string? MercenaryText(UnitBirth record, bool tech)
    {
        if (record.IsMercenary && MercenaryPrices.IsHireable(record.Unit.Type) && _own.ContainsKey(record.Unit))
        {
            return string.Create(CultureInfo.InvariantCulture, $"¤{MercenaryPrices.Upkeep(_view.Settings, record.Unit.Type, tech && record.Advanced)}/turn");
        }

        if (record.IsMercenary && MercenaryPrices.IsHireable(record.Unit.Type) && _view.OtherUnits.FirstOrDefault(other => other.Id == record.Unit) is { } seen && seen.Owner != Owner.Neutral)
        {
            return SideNames.Of(_map, _view, seen.Owner);
        }

        return record.ForHire ? "For Hire" : null;
    }
}
