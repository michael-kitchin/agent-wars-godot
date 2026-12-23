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
public sealed record CombatRuleGateInput
{
    /// <summary>The rules of the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the rules of the loaded map.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapRules Rules { get; init; }

    /// <summary>The bonus levels of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the bonus levels of the match.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchBonuses Bonuses { get; init; }

    /// <summary>The units the seat knows, its own and others.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the units the seat knows, its own and others.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<GateUnit> Units { get; init; }

    /// <summary>Whether a known hex holds a fortification.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a known hex holds a fortification.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasFortifiedHexes { get; init; }

    /// <summary>Whether the seat has an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat has an air unit.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirUnits { get; init; }

    /// <summary>Whether the seat has a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat has a ship.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasNavalUnits { get; init; }

    /// <summary>Whether the seat has a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat has a missile.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasMissileUnits { get; init; }

    /// <summary>Whether a ship can still be queued.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a ship can still be queued.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanBuildNaval { get; init; }

    /// <summary>Whether a missile can still be queued.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether a missile can still be queued.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanBuildMissile { get; init; }

    /// <summary>Whether standing orders are offered.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether standing orders are offered.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandingOrdersIssuable { get; init; }

    /// <summary>Whether production is offered.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether production is offered.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ProductionEnabled { get; init; }

    /// <summary>The advice added after the ranged target choice.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the advice added after the ranged target choice.</para>
    /// <para>When to use: Set it when a <see cref="CombatRuleGateInput"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string RangedTargetHint { get; init; }
}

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
