using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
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
    /// <summary>The options of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Carries step losses into the rule gates, which change the prices and the rules that are told.</para>
    /// <para>When to use: When the gates are made.</para>
    /// <para>Expected outcome: The settings of the match that the prompt is for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchSettings Settings { get; init; }

    /// <summary>The rules of the loaded map.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's ranges and costs into the rule gates, whose rule texts quote them.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the map profile; read by <see cref="SituationGates.For"/>, which passes it into the <see cref="RuleTextGates"/>.</para>
    /// <para>Expected outcome: The rules of the map in play; never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapRules Rules { get; init; }

    /// <summary>Gets the map ID, which sets the odds of weather attrition.</summary>
    /// <remarks>
    /// <para>Purpose: A turn is a month on the global map and a week on a regional one.</para>
    /// <para>When to use: By the attrition rule.</para>
    /// <para>Expected outcome: A map ID of the catalog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string MapId { get; init; }

    /// <summary>The bonus levels that the match was set up with.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the tech and weather settings into the rule gates, whose rule texts depend on them.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the match settings; read by <see cref="SituationGates.For"/>, which passes it into the <see cref="RuleTextGates"/>.</para>
    /// <para>Expected outcome: The match's bonuses; <see cref="MatchBonuses.Off"/> when every bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchBonuses Bonuses { get; init; }

    /// <summary>Every unit in the seat's view, its own and those of other owners.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the missile casualty sentence and the weather air sentence are needed for this roster.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the commander's view; read by <see cref="SituationGates.For"/>.</para>
    /// <para>Expected outcome: Empty means the roster is unknown, and both sentences are then kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<GateUnit> Units { get; init; }

    /// <summary>Whether a hex that the seat knows the fortifications of holds at least one fortification.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="ProductionEnabled"/>, decides whether the fortification rule is written.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the match's fortified hexes and the seat's perspective; read by <see cref="SituationGates.For"/>.</para>
    /// <para>Expected outcome: True keeps the fortification rule even when the seat cannot build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasFortifiedHexes { get; init; }

    /// <summary>Whether the seat owns an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the air words of the combat and movement rules.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the seat's units; read by <see cref="SituationGates.For"/>, which copies it into the <see cref="RuleTextGates"/>.</para>
    /// <para>Expected outcome: True writes the air parts of the rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirUnits { get; init; }

    /// <summary>Whether the seat owns a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the naval clause of the movement rules.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the seat's units; read by <see cref="SituationGates.For"/>, which copies it into the <see cref="RuleTextGates"/>.</para>
    /// <para>Expected outcome: True writes the naval clause; so does <see cref="CanBuildNaval"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasNavalUnits { get; init; }

    /// <summary>Whether the seat owns a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the missile rules of the prompt.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the seat's units; read by <see cref="SituationGates.For"/>, which copies it into the <see cref="RuleTextGates"/>.</para>
    /// <para>Expected outcome: True writes the missile rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasMissileUnits { get; init; }

    /// <summary>Whether the seat can still queue a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the naval rules in the prompt for a seat that has no ship yet but could build one.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the seat's build capabilities, which are both false when production is off; read by <see cref="SituationGates.For"/>.</para>
    /// <para>Expected outcome: True writes the naval clause even with no ship.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanBuildNaval { get; init; }

    /// <summary>Whether the seat can still queue a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the missile rules in the prompt for a seat that has no missile yet but could build one.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the seat's build capabilities; read by <see cref="SituationGates.For"/>.</para>
    /// <para>Expected outcome: True writes the missile rule even when the seat has no missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanBuildMissile { get; init; }

    /// <summary>Whether the seat may give standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the Holding Fire rule and the wording of the movement budget.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the tool flags; read by <see cref="SituationGates.For"/>, which copies it into <see cref="RuleTextGates.OrdersEnabled"/>.</para>
    /// <para>Expected outcome: False leaves out the Holding Fire rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StandingOrdersIssuable { get; init; }

    /// <summary>Whether the production tools are listed.</summary>
    /// <remarks>
    /// <para>Purpose: With <see cref="HasFortifiedHexes"/>, decides whether the fortification rule is written, since a seat that can build may fortify.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules from the tool flags; read by <see cref="SituationGates.For"/>.</para>
    /// <para>Expected outcome: True keeps the fortification rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ProductionEnabled { get; init; }

    /// <summary>The advice appended to the sentence about choosing a ranged target.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller add to the ranged attack rule without changing its text.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> when it writes the rules, which passes an empty string; read by <see cref="SituationGates.For"/>, which copies it into <see cref="RuleTextGates.RangedTargetHint"/>.</para>
    /// <para>Expected outcome: Text placed straight after <c>targetUnitId</c>, so it brings its own leading space; an empty string adds nothing.</para>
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
            Settings = input.Settings,
            MapId = input.MapId,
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
