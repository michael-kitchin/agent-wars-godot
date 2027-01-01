using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Strength;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The battle's side of an estimate_combat call.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTacticalCombatEstimationTheater</c>: finds sub-units, lists a cell's fighters, and gives range, cover, weather and bonus numbers under battle rules.</para>
/// <para>When to use: By <see cref="BattleEstimateTool"/> for one call.</para>
/// <para>Expected outcome: Reads the battle and never changes it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleEstimateField
{
    /// <summary>Starts the field of one call.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the call's facts.</para>
    /// <para>When to use: Once per call.</para>
    /// <para>Expected outcome: A field with no warnings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The battle view</param>
    /// <param name="ranged">True for a ranged engagement</param>
    /// <param name="target">The target cell</param>
    public BattleEstimateField(BattleView view, bool ranged, HexCell target)
    {
        View = view;
        Ranged = ranged;
        Target = target;
    }

    /// <summary>Gets the battle view.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the battle, its terrain and the asking seat.</para>
    /// <para>When to use: By the side builders.</para>
    /// <para>Expected outcome: The view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleView View { get; }

    /// <summary>Gets whether the engagement is ranged.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged rolls use cover and weather, melee rolls do not.</para>
    /// <para>When to use: By the number builders.</para>
    /// <para>Expected outcome: True for ranged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Ranged { get; }

    /// <summary>Gets the target cell.</summary>
    /// <remarks>
    /// <para>Purpose: Where the engagement happens.</para>
    /// <para>When to use: By the side builders.</para>
    /// <para>Expected outcome: A cell of the battle map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Target { get; }

    /// <summary>Gets the warnings of the call.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the notes written at the end of the answer.</para>
    /// <para>When to use: By the side builders.</para>
    /// <para>Expected outcome: Starts empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string> Warnings { get; } = [];

    /// <summary>Gets the engagement as the answer writes it.</summary>
    /// <remarks>
    /// <para>Purpose: One spelling for the answer and the messages.</para>
    /// <para>When to use: When writing text.</para>
    /// <para>Expected outcome: <c>ranged</c> or <c>melee</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string EngagementName => Ranged ? "ranged" : "melee";

    /// <summary>Finds one sub-unit for the estimate.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>findUnit</c>. Cargo embarked at sea sits out a ranged engagement.</para>
    /// <para>When to use: For each named unit.</para>
    /// <para>Expected outcome: The unit, or the reference's error text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The sub-unit id as the model wrote it</param>
    public (EstimateUnit? Unit, string? Error) Find(string id)
    {
        GameLog.Trace("Finding {0} for a battle estimate", id);
        if (View.Find(id) is not { } found)
        {
            return (null, $"Unit not found: {id}");
        }

        return Excluded(found)
            ? (null, $"{id} is embarked on a naval unit at sea and does not take part in {EngagementName} combat")
            : (Convert(found), null);
    }

    /// <summary>Lists the sub-units that stand in the target cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listUnitsAt</c>: the fighters, and the cargo that sits out a ranged engagement.</para>
    /// <para>When to use: When no defenders are named.</para>
    /// <para>Expected outcome: Two lists in battle order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<EstimateUnit> Fighting, ImmutableArray<EstimateUnit> SittingOut) UnitsAtTarget()
    {
        ImmutableArray<SubUnit> here = [.. View.Battle.SubUnits.Where(unit => View.Anchor(unit) == Target)];
        return ([.. here.Where(unit => !Excluded(unit)).Select(Convert)], [.. here.Where(Excluded).Select(Convert)]);
    }

    /// <summary>Tells whether a unit type may fire from a cell at the target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>tacticalRangedDirectFirePassesTerrainAndRange</c>.</para>
    /// <para>When to use: When ranged attackers are filtered.</para>
    /// <para>Expected outcome: True when range, terrain and line of sight allow the shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type</param>
    /// <param name="from">The cell it fires from</param>
    public bool CanFire(UnitType type, HexCell from) =>
        FireTerrain.DirectShotPasses(View.Context.Terrain, View.Area.CellSet, type, from, Target);

    /// <summary>Describes how far a unit type reaches from a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>describeFireReach</c>.</para>
    /// <para>When to use: In return fire details and in the refusal text.</para>
    /// <para>Expected outcome: The reference's wording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type</param>
    /// <param name="from">The cell it fires from</param>
    public string DescribeReach(UnitType type, HexCell from) =>
        type == UnitType.Air ? "anywhere in the battle, airport intact" : $"battle range {FireTerrain.MaxRange(View.Context.Terrain, type, from)}";

    /// <summary>Tells whether a defender can answer fire from any of the attackers' cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canDefenderReturnFireAtAnyAttackerHex</c> under the battle's context.</para>
    /// <para>When to use: For each defender of a ranged estimate with real attackers.</para>
    /// <para>Expected outcome: True when the defender may fire back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="defender">The defender</param>
    /// <param name="attackerCells">The attackers' cells</param>
    public bool CanReturnFire(EstimateUnit defender, IEnumerable<HexCell> attackerCells)
    {
        ArgumentNullException.ThrowIfNull(defender);
        return ReturnFire.CanFireAtAny(View.Context, Stand(defender, defender.Cell), attackerCells);
    }

    /// <summary>Gives a ranged attack's weather penalty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>rangedWeatherPenalty</c>: the battle has one weather for every cell.</para>
    /// <para>When to use: For ranged attackers and for return fire.</para>
    /// <para>Expected outcome: The penalty, 0 when the weather bonus is off or no weather is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The shooter</param>
    public int RangedPenalty(EstimateUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return View.Battle.Weather is { } weather ? WeatherRules.RangedPenalty(unit.Type, weather, unit.Tags, View.Battle.WeatherLevel) : 0;
    }

    /// <summary>Gives a unit's weather penalty for the engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Only a ranged engagement is penalised.</para>
    /// <para>When to use: For attackers.</para>
    /// <para>Expected outcome: The ranged penalty, or 0 for melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker</param>
    public int AttackPenalty(EstimateUnit unit) => Ranged ? RangedPenalty(unit) : 0;

    /// <summary>Gives the cover that the target cell gives against a shooter.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>targetCoverFor</c>: ranged only.</para>
    /// <para>When to use: For attackers.</para>
    /// <para>Expected outcome: The cover, 0 for melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker</param>
    public int CoverAgainst(EstimateUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return Ranged ? BattleCover.Of(View.Context.Terrain, Target, unit.Type == UnitType.Air ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface) : 0;
    }

    /// <summary>Adds the origin and tech bonuses of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the origin and tech lookups of the battle theater.</para>
    /// <para>When to use: For real units.</para>
    /// <para>Expected outcome: The unit with its bonuses, or the same unit when it is not in the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit</param>
    /// <param name="rollCell">The cell the roll is made in</param>
    public EstimateUnit WithBonuses(EstimateUnit unit, HexCell rollCell)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (View.Find(unit.Id) is not { } source)
        {
            return unit;
        }

        return unit with
        {
            OriginBonus = BattleHitNumbers.OriginBonus(View.Context, source, rollCell),
            TechAttack = BattleHitNumbers.TechAttack(View.Context, source),
            TechDefense = BattleHitNumbers.TechDefense(View.Context, source),
        };
    }

    /// <summary>Gives the hits that a fortified cell absorbs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the battle branch of <c>defenderSoakForEstimate</c>: one hit, when the cell is core and its fortification belongs to the defender, who is not the asking seat.</para>
    /// <para>When to use: Before the prediction.</para>
    /// <para>Expected outcome: 0 or 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="defender">The first defender's owner, or null</param>
    public int Soak(Owner? defender)
    {
        Owner? cellOwner = View.Battle.FortificationOwners.TryGetValue(Target, out Owner owner) ? owner : null;
        Owner? defending = defender ?? cellOwner;
        if (defending is null || defending.Value.Seat == View.Seat)
        {
            return 0;
        }

        return View.Area.IsCore(Target) && cellOwner == defending ? 1 : 0;
    }

    /// <summary>Makes a stand-in sub-unit for a rules check.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's fire rules take sub-units, and an assumed or moved unit has none.</para>
    /// <para>When to use: By <see cref="CanReturnFire"/>.</para>
    /// <para>Expected outcome: A sub-unit of the asking side with the given type and cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit to stand for</param>
    /// <param name="cell">The cell it stands in</param>
    private SubUnit Stand(EstimateUnit unit, HexCell cell) =>
        new(new SubUnitId(new UnitId(new SideCode(SeatKind.Human, 1), unit.Type, 1), 1), unit.Owner ?? View.Own, unit.Type, cell);

    /// <summary>Tells whether a sub-unit sits out a ranged engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isExcluded</c>.</para>
    /// <para>When to use: When units are found or listed.</para>
    /// <para>Expected outcome: True for cargo embarked at sea in a ranged engagement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit</param>
    private bool Excluded(SubUnit unit) => Ranged && ReturnFire.IsEmbarkedLandExcluded(View.Context.Terrain, View.Battle.SubUnits, unit);

    /// <summary>Converts a sub-unit into an estimate unit at its movement anchor.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>toCombatUnit</c>.</para>
    /// <para>When to use: For every found or listed unit.</para>
    /// <para>Expected outcome: The unit with its weather tags.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit</param>
    private EstimateUnit Convert(SubUnit unit) =>
        new(unit.Id.ToString(), StoredText.Of(unit.Type), unit.Type, unit.Owner, View.Anchor(unit), View.Context.FactsOf(unit).Tags) { HitsLeft = UnitStrength.HitsLeft(View.Context.State.Settings, unit.Type, unit.StepsLost) };
}
