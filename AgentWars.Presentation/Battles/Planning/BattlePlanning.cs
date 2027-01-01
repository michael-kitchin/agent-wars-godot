using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>A battle as the rules see it, rebuilt from what the host sent a client.</summary>
/// <remarks>
/// <para>Purpose: The rule checks of the core take a <see cref="Battle"/> and its <see cref="BattleContext"/>. A client holds a <see cref="BattleView"/> and a <see cref="MatchView"/>, so this class builds the objects the checks need. The client uses them only to warn early. The host's answer always wins.</para>
/// <para>When to use: Build one for each view of a battle, and drop it with the view. It keeps one march plan cache for the beat.</para>
/// <para>Expected outcome: Immutable apart from the cache. Legal destinations, ranged targets, ranges and hit numbers equal the host's for the viewer's own sub-units, except that a sub-unit whose strategic unit has no birth in the list takes its origin from the state's unit, and the origin area of a unit cannot be rebuilt.</para>
/// <para>Exceptions: <see cref="FormatException"/> when a sub-unit's ID cannot be read.</para>
/// </remarks>
public sealed class BattlePlanning
{
    /// <summary>The sub-units by ID.</summary>
    private readonly Dictionary<SubUnitId, SubUnit> _byId;

    /// <summary>Wraps the rebuilt battle.</summary>
    /// <param name="view">The view the battle was built from.</param>
    /// <param name="context">The rebuilt context.</param>
    /// <param name="player">The viewer's side.</param>
    private BattlePlanning(BattleView view, BattleContext context, Owner player)
    {
        View = view;
        Context = context;
        Player = player;
        Cache = new MarchPlanCache();
        _byId = context.Battle.SubUnits.ToDictionary(unit => unit.Id);
    }

    /// <summary>The view the battle was built from.</summary>
    /// <remarks>
    /// <para>Purpose: Beat, parties, cells and cargo as the host sent them.</para>
    /// <para>When to use: By everything that reads the battle.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleView View { get; }

    /// <summary>The context that the core's checks take.</summary>
    /// <remarks>
    /// <para>Purpose: The map, the state, the battle, its area and its terrain.</para>
    /// <para>When to use: By every check of the core.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleContext Context { get; }

    /// <summary>The battle in the context.</summary>
    public Battle Battle => Context.Battle;

    /// <summary>The viewer's side.</summary>
    /// <remarks>
    /// <para>Purpose: Whose sub-units the player may order.</para>
    /// <para>When to use: By the planner.</para>
    /// <para>Expected outcome: The owner of the viewer's seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner Player { get; }

    /// <summary>The march plans of the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The core memoizes route searches in it.</para>
    /// <para>When to use: By every check that plans a march.</para>
    /// <para>Expected outcome: One cache for this object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MarchPlanCache Cache { get; }

    /// <summary>Finds a sub-unit by its ID.</summary>
    /// <param name="id">The ID.</param>
    public SubUnit? Find(SubUnitId id) => _byId.GetValueOrDefault(id);

    /// <summary>Finds a sub-unit by the stand-in unit ID that the board uses for it.</summary>
    /// <param name="standIn">The stand-in ID.</param>
    public SubUnit? Find(UnitId standIn) => TacticalLossIds.Decode(standIn) is { } id ? Find(id) : null;

    /// <summary>Lists the viewer's own sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: The units the player may give orders to.</para>
    /// <para>When to use: By the planner and the panels.</para>
    /// <para>Expected outcome: The viewer's sub-units in the battle's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<SubUnit> Own => Battle.SubUnits.Where(unit => unit.Owner == Player);

    /// <summary>Builds the battle from a client's views.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the battle that the host's rules play, from its cells, rows, weather and bonus levels.</para>
    /// <para>When to use: When a view of a battle is shown.</para>
    /// <para>Expected outcome: The planning object.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument, <see cref="FormatException"/> for an ID that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="world">The newest world view of the seat, for the state and the options.</param>
    /// <param name="view">The battle's view.</param>
    /// <param name="births">The birth facts of the seat's units, or empty.</param>
    /// <param name="viewer">The viewer's seat.</param>
    public static BattlePlanning From(GameMap map, MatchView world, BattleView view, ImmutableArray<UnitBirth> births, SeatId viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(view);
        Dictionary<UnitId, UnitBirth> birthOf = births.IsDefault ? [] : births.GroupBy(birth => birth.Unit).ToDictionary(group => group.Key, group => group.First());
        ImmutableArray<SubUnit> units =
        [
            .. view.Units.Select(row =>
            {
                SubUnitId id = SubUnitId.TryParse(row.Id) ?? throw new FormatException("A sub-unit's ID cannot be read.");
                UnitOrigin? origin = birthOf.TryGetValue(id.Parent, out UnitBirth? birth) ? new UnitOrigin(birth.Cell, null, birth.Terrain, false) : null;
                return new SubUnit(id, row.Owner, row.Type, row.Cell) { EmbarkedOn = SubUnitId.TryParse(row.EmbarkedOn), IsMercenary = row.IsMercenary, Origin = origin, StepsLost = row.StepsLost };
            }),
        ];
        MatchBonuses bonuses = world.Settings.Bonuses;
        bool weatherOn = bonuses.Weather != BonusLevel.Off;
        var battle = new Battle(new BattleId(view.Id), view.Hex, view.StrategicTurn, new BattleParties(view.Lead, view.Opposing, view.Shape), units)
        {
            Beat = view.Beat,
            QuietBeatStreak = view.QuietBeatStreak,
            EndReason = view.EndReason,
            FortificationOwners = view.Cells.Where(cell => cell.Fortified is not null).ToImmutableSortedDictionary(cell => cell.Cell, cell => cell.Fortified!.Value),
            Weather = weatherOn ? WeatherRules.StateAt(map, view.Hex, view.StrategicTurn, bonuses.StartMonth) : null,
            WeatherLevel = weatherOn ? bonuses.Weather : BonusLevel.Off,
            TerrainBonus = bonuses.Terrain != BonusLevel.Off,
            TechLevel = bonuses.Tech,
            TerrainKinds = view.Cells.ToImmutableSortedDictionary(cell => cell.Cell, cell => cell.Terrain),
            Seaports = [.. view.Cells.Where(cell => cell.Seaport).Select(cell => cell.Cell)],
            Airports = [.. view.Cells.Where(cell => cell.Airport).Select(cell => cell.Cell)],
            Urban = [.. view.Cells.Where(cell => cell.Urban).Select(cell => cell.Cell)],
            Rubble = [.. view.Cells.Where(cell => cell.Rubble).Select(cell => cell.Cell)],
        };
        MatchState state = PlanningState.From(map, world);
        return new BattlePlanning(view, BattleContext.Of(map, state, battle), Owner.Of(viewer));
    }
}
