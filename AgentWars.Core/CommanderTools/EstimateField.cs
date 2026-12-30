using System.Collections.Immutable;
using AgentWars.Core.Strength;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>One unit in a combat estimate, real or assumed.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>CombatUnit</c>: who it is, where it stands, and the numbers that change its hit threshold.</para>
/// <para>When to use: By the combat estimate.</para>
/// <para>Expected outcome: An immutable value. An unknown type name rolls like infantry and keeps its name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit ID, or <c>assumed-attacker-N</c> for an assumed one.</param>
/// <param name="TypeName">The type as named in the call.</param>
/// <param name="Type">The type that rolls.</param>
/// <param name="Owner">The owner, or null for an assumed unit.</param>
/// <param name="Cell">The hex the unit stands on.</param>
/// <param name="Tags">The weather the unit is used to.</param>
internal sealed record EstimateUnit(string Id, string TypeName, UnitType Type, Owner? Owner, HexCell Cell, ImmutableArray<WeatherState> Tags)
{
    /// <summary>The hit bonus for fighting near home.</summary>
    /// <remarks>
    /// <para>Purpose: Added to the threshold.</para>
    /// <para>When to use: Read when a threshold is computed.</para>
    /// <para>Expected outcome: 0, 2 or 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int OriginBonus { get; init; }

    /// <summary>The attack bonus for advanced tech.</summary>
    /// <remarks>
    /// <para>Purpose: Added to the attack threshold.</para>
    /// <para>When to use: Read when a threshold is computed.</para>
    /// <para>Expected outcome: 0 or 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TechAttack { get; init; }

    /// <summary>The defense bonus for advanced tech.</summary>
    /// <remarks>
    /// <para>Purpose: Added to the defense threshold.</para>
    /// <para>When to use: Read when a threshold is computed.</para>
    /// <para>Expected outcome: 0 or 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TechDefense { get; init; }

    /// <summary>The weather penalty on the attack.</summary>
    /// <remarks>
    /// <para>Purpose: Taken off the printed attack.</para>
    /// <para>When to use: Read when a threshold is computed.</para>
    /// <para>Expected outcome: 0, 3 or 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int WeatherPenalty { get; init; }

    /// <summary>The terrain cover of the target.</summary>
    /// <remarks>
    /// <para>Purpose: Taken off the printed attack of a shooter.</para>
    /// <para>When to use: Read when a threshold is computed.</para>
    /// <para>Expected outcome: 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Cover { get; init; }

    /// <summary>Gets the hits the unit can still take.</summary>
    /// <remarks>
    /// <para>Purpose: With step losses a unit may take several hits.</para>
    /// <para>When to use: When hits become units destroyed.</para>
    /// <para>Expected outcome: 1 with step losses off and for a sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int HitsLeft { get; init; } = 1;

    /// <summary>Gives the number the unit must roll under when it attacks.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>attackHitThreshold</c>.</para>
    /// <para>When to use: For attack chances and summaries.</para>
    /// <para>Expected outcome: 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int AttackThreshold() => HitNumbers.Attack(Type, WeatherPenalty, Cover, OriginBonus, TechAttack);

    /// <summary>Gives the number the unit must roll under when it defends.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>defenseHitThreshold</c>.</para>
    /// <para>When to use: For defense chances and summaries.</para>
    /// <para>Expected outcome: 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int DefenseThreshold() => HitNumbers.Defense(Type, OriginBonus, TechDefense);
}

/// <summary>The place and rules of one combat estimate.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic theater of <c>combatEstimationTheater.ts</c>: it finds units, and tells weather, cover, reach and bonuses for them.</para>
/// <para>When to use: By the combat estimate, once for each call.</para>
/// <para>Expected outcome: Answers about units on the seat's view of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class EstimateField
{
    /// <summary>Starts the field of one call.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the engagement and the target hex.</para>
    /// <para>When to use: Once for each call of estimate_combat.</para>
    /// <para>Expected outcome: An empty list of warnings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="ranged">True for ranged fire, false for melee.</param>
    /// <param name="target">The target hex.</param>
    public EstimateField(ConsultWorkspace workspace, bool ranged, HexCell target)
    {
        Workspace = workspace;
        Ranged = ranged;
        Target = target;
    }

    /// <summary>The consultation's workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the map, the seat's view and the live state.</para>
    /// <para>When to use: Read by the side builders.</para>
    /// <para>Expected outcome: The workspace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultWorkspace Workspace { get; }

    /// <summary>True for ranged fire.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged fire has cover, weather and reach rules that melee does not.</para>
    /// <para>When to use: Read by the side builders.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Ranged { get; }

    /// <summary>The target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Where the engagement happens.</para>
    /// <para>When to use: Read by the side builders.</para>
    /// <para>Expected outcome: A hex on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Target { get; }

    /// <summary>The warnings of the call.</summary>
    /// <remarks>
    /// <para>Purpose: Collects what the estimate left out.</para>
    /// <para>When to use: Read at the end of the call.</para>
    /// <para>Expected outcome: A list that may stay empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<string> Warnings { get; } = [];

    /// <summary>The name of the engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Goes into messages.</para>
    /// <para>When to use: Read when text is written.</para>
    /// <para>Expected outcome: <c>ranged</c> or <c>melee</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string EngagementName => Ranged ? "ranged" : "melee";

    /// <summary>Finds a unit the seat can see.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>findUnit</c>. A land unit on a carrier at sea does not take part in combat.</para>
    /// <para>When to use: For each unit ID of a call.</para>
    /// <para>Expected outcome: The unit, or the reference's error text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    public (EstimateUnit? Unit, string? Error) Find(string id)
    {
        GameLog.Trace("Finding {0} for an estimate", id);
        MatchUnit? found = Workspace.View.Units.FirstOrDefault(unit => string.Equals(StoredText.Of(unit.Id), id, StringComparison.Ordinal));
        if (found is null)
        {
            return (null, $"Unit not found: {id}");
        }

        return UnitBonusFields.IsEmbarkedAtSea(found, Workspace.Map)
            ? (null, $"{id} is embarked on a naval unit at sea and does not take part in {EngagementName} combat")
            : (Convert(found), null);
    }

    /// <summary>Lists the units on the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>listUnitsAt</c>: the units that fight, and the ones that sit out.</para>
    /// <para>When to use: For defenders that the call does not name.</para>
    /// <para>Expected outcome: Both lists, in the seat's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<EstimateUnit> Fighting, ImmutableArray<EstimateUnit> SittingOut) UnitsAtTarget()
    {
        ImmutableArray<MatchUnit> here = [.. Workspace.View.Units.Where(unit => unit.Cell == Target)];
        return ([.. here.Where(unit => !UnitBonusFields.IsEmbarkedAtSea(unit, Workspace.Map)).Select(Convert)], [.. here.Where(unit => UnitBonusFields.IsEmbarkedAtSea(unit, Workspace.Map)).Select(Convert)]);
    }

    /// <summary>Tells whether a unit type can fire from a hex at the target.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canFireAt</c> of the strategic theater: the straight distance must not exceed the range.</para>
    /// <para>When to use: For each real attacker of a ranged call.</para>
    /// <para>Expected outcome: True when in reach.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="from">The hex it fires from.</param>
    public bool CanFire(UnitType type, HexCell from) => HexRange.Distance(from, Target) is { } distance && AssessUnitTool.StrategicRange(type) >= distance;

    /// <summary>Describes the reach of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>describeFireReach</c> of the strategic theater.</para>
    /// <para>When to use: In messages about range.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static string DescribeReach(UnitType type) => type == UnitType.Air ? $"strike range {CombatValues.AirStrikeRange}, airport intact" : $"range {AssessUnitTool.StrategicRange(type)}";

    /// <summary>Tells whether a defender can return fire at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canDefenderReturnFireAtAnyAttackerHex</c>, strategic mode. An air unit needs an intact airport, and any other needs a range of at least 1.</para>
    /// <para>When to use: For each defender of a ranged call with real attackers.</para>
    /// <para>Expected outcome: True when the defender reaches one of the hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="defender">The defender, standing on the target hex.</param>
    /// <param name="attackerHexes">The hexes the attackers fire from.</param>
    public bool CanReturnFire(EstimateUnit defender, IEnumerable<HexCell> attackerHexes)
    {
        ArgumentNullException.ThrowIfNull(defender);
        ArgumentNullException.ThrowIfNull(attackerHexes);
        if (defender.Type == UnitType.Air)
        {
            return Workspace.State.Infrastructure.GetValueOrDefault(defender.Cell).Airports > 0
                && attackerHexes.Any(hex => HexRange.IsWithin(defender.Cell, hex, CombatValues.AirStrikeRange));
        }

        int range = AssessUnitTool.StrategicRange(defender.Type);
        return range >= 1 && attackerHexes.Any(hex => HexRange.IsWithin(defender.Cell, hex, range));
    }

    /// <summary>Gives the weather penalty of an attacker.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>weatherAttackPenaltyFor</c>. Only ranged fire is held back by weather, and air strikes look at the base and the target.</para>
    /// <para>When to use: For each attacker of a ranged call.</para>
    /// <para>Expected outcome: 0, 3 or 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker.</param>
    public int AttackPenalty(EstimateUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!Ranged)
        {
            return 0;
        }

        MatchBonuses bonuses = Workspace.State.Settings.Bonuses;
        return unit.Type == UnitType.Air
            ? WeatherRules.AirStrikePenalty(WeatherAt(unit.Cell), WeatherAt(Target), unit.Tags, bonuses.Weather)
            : WeatherRules.RangedPenalty(unit.Type, WeatherAt(unit.Cell), unit.Tags, bonuses.Weather);
    }

    /// <summary>Gives the weather penalty of a unit that fires back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>returnFireWeatherPenaltyFor</c>. Return fire counts as ranged fire from the unit's own hex.</para>
    /// <para>When to use: For each defender that can return fire.</para>
    /// <para>Expected outcome: 0, 3 or 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The defender.</param>
    public int ReturnFirePenalty(EstimateUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return WeatherRules.RangedPenalty(unit.Type, WeatherAt(unit.Cell), unit.Tags, Workspace.State.Settings.Bonuses.Weather);
    }

    /// <summary>Gives the cover of the target against a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>targetCoverFor</c>: ranged fire only, with air and surface shooters told apart.</para>
    /// <para>When to use: For each attacker.</para>
    /// <para>Expected outcome: 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker.</param>
    public int CoverAgainst(EstimateUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return Ranged ? HitNumbers.Cover(Workspace.Map, Target, unit.Type == UnitType.Air ? TerrainCoverShooter.Air : TerrainCoverShooter.Surface) : 0;
    }

    /// <summary>Stamps the origin and tech bonuses on a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>withEstimateOriginBonus</c> and <c>withEstimateTechBonus</c>. An assumed unit has no origin and gets no bonus.</para>
    /// <para>When to use: For real units, with the hex they would roll on.</para>
    /// <para>Expected outcome: The unit with its bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="rollCell">The hex the origin bonus is read for.</param>
    public EstimateUnit WithBonuses(EstimateUnit unit, HexCell rollCell)
    {
        ArgumentNullException.ThrowIfNull(unit);
        MatchBonuses bonuses = Workspace.State.Settings.Bonuses;
        MatchUnit? source = Workspace.View.Units.FirstOrDefault(candidate => string.Equals(StoredText.Of(candidate.Id), unit.Id, StringComparison.Ordinal));
        if (source is null)
        {
            return unit;
        }

        bool advanced = TechRules.IsAdvanced(Workspace.Map, source.Origin.StrategicCell);
        return unit with
        {
            OriginBonus = UnitBonusFields.OriginAmount(Workspace.Map, bonuses, source, rollCell),
            TechAttack = TechRules.AttackBonus(advanced, bonuses.Tech),
            TechDefense = TechRules.DefenseBonus(advanced, bonuses.Tech),
        };
    }

    /// <summary>Turns a match unit into an estimate unit.</summary>
    /// <remarks>
    /// <para>Purpose: Carries over the type, owner, hex and the weather tags of the birth hex.</para>
    /// <para>When to use: By the finders.</para>
    /// <para>Expected outcome: A unit with no bonuses yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    private EstimateUnit Convert(MatchUnit unit) =>
        new(StoredText.Of(unit.Id), StoredText.Of(unit.Type), unit.Type, unit.Owner, unit.Cell, WeatherRules.TagsFor(Workspace.Map, unit.Origin.StrategicCell)) { HitsLeft = UnitStrength.HitsLeft(Workspace.State.Settings, unit) };

    /// <summary>Gives the weather on a hex this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the weather of the match's calendar.</para>
    /// <para>When to use: For penalties.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    private WeatherState WeatherAt(HexCell cell) =>
        WeatherRules.StateAt(Workspace.Map, cell, Workspace.State.TurnNumber, Workspace.State.Settings.Bonuses.StartMonth);
}
