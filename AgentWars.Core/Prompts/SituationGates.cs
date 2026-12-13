using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>One unit as the rule gates read it.</summary>
/// <remarks>
/// <para>Purpose: Lets the gates look at a roster without a whole unit.</para>
/// <para>When to use: Built from the units a seat knows.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit's type.</param>
/// <param name="Own">Whether the commanded seat owns the unit.</param>
public readonly record struct GateUnit(UnitType Type, bool Own);

/// <summary>The facts about a briefing that choose its rule clauses.</summary>
/// <remarks>
/// <para>Purpose: Gathers what the reference reads from the snapshot, so the gate code never touches match state.</para>
/// <para>When to use: Built by the system prompt builder.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rules">The rules of the loaded map.</param>
/// <param name="Bonuses">The bonus levels of the match.</param>
/// <param name="Units">The units the seat knows, its own and others.</param>
/// <param name="HasFortifiedHexes">Whether a known hex holds a fortification.</param>
/// <param name="HasAirUnits">Whether the seat has an air unit.</param>
/// <param name="HasNavalUnits">Whether the seat has a ship.</param>
/// <param name="HasMissileUnits">Whether the seat has a missile.</param>
/// <param name="CanBuildNaval">Whether a ship can still be queued.</param>
/// <param name="CanBuildMissile">Whether a missile can still be queued.</param>
/// <param name="StandingOrdersIssuable">Whether standing orders are offered.</param>
/// <param name="ProductionEnabled">Whether production is offered.</param>
/// <param name="RangedTargetHint">The advice added after the ranged target choice.</param>
public sealed record CombatRuleGateInput(
    MapRules Rules,
    MatchBonuses Bonuses,
    ImmutableArray<GateUnit> Units,
    bool HasFortifiedHexes,
    bool HasAirUnits,
    bool HasNavalUnits,
    bool HasMissileUnits,
    bool CanBuildNaval,
    bool CanBuildMissile,
    bool StandingOrdersIssuable,
    bool ProductionEnabled,
    string RangedTargetHint);

/// <summary>Chooses the rule clauses of a strategic prompt.</summary>
/// <remarks>
/// <para>Purpose: Keeps the prompt from teaching rules about units that the seat and its enemies do not have.</para>
/// <para>When to use: Called by the system prompt builder.</para>
/// <para>Expected outcome: A <see cref="RuleTextGates"/> value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SituationGates
{
    /// <summary>Turns the facts of a briefing into rule gates.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the reference's rules for leaving a clause out.</para>
    /// <para>When to use: Called once for each prompt.</para>
    /// <para>Expected outcome: Gates in which the missile casualty sentence, the fortification rule and the weather air sentence follow the roster and the production setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts of the briefing.</param>
    public static RuleTextGates For(CombatRuleGateInput input)
    {
        GameLog.Trace("Choosing the rule gates for {0} known units", input.Units.Length);
        bool rosterKnown = input.Units.Length > 0;
        bool anyMissile = input.Units.Any(unit => unit.Type == UnitType.Missile);
        bool ownAir = input.Units.Any(unit => unit.Own && unit.Type == UnitType.Air);
        return new RuleTextGates(input.Rules, input.Bonuses)
        {
            HasAirUnits = input.HasAirUnits,
            HasNavalUnits = input.HasNavalUnits,
            HasMissileUnits = input.HasMissileUnits,
            CanBuildNaval = input.CanBuildNaval,
            CanBuildMissile = input.CanBuildMissile,
            OrdersEnabled = input.StandingOrdersIssuable,
            RangedTargetHint = input.RangedTargetHint,
            IncludeMissileCasualty = !rosterKnown || anyMissile,
            IncludeFortificationRule = input.ProductionEnabled || input.HasFortifiedHexes,
            IncludeWeatherAirSentence = !rosterKnown || ownAir,
        };
    }
}
