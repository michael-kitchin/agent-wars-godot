using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Prompts;

/// <summary>How much of the mercenary rules a prompt teaches.</summary>
/// <remarks>
/// <para>Purpose: Lets a seat that cannot hire read only about upkeep, or nothing.</para>
/// <para>When to use: Chosen by the prompt builder from the tools offered and the units the seat has.</para>
/// <para>Expected outcome: Full, upkeep only, or none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MercenaryRuleLevel
{
    /// <summary>No mercenary text.</summary>
    /// <remarks>
    /// <para>Purpose: The seat has no mercenaries and cannot hire.</para>
    /// <para>When to use: Used when production is off and no unit is a mercenary.</para>
    /// <para>Expected outcome: The section is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>Only the upkeep paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that cannot hire still pays for the mercenaries it holds.</para>
    /// <para>When to use: Used when production is off and a unit is a mercenary.</para>
    /// <para>Expected outcome: One paragraph about upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Upkeep,

    /// <summary>The whole mercenary rules.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that can hire needs every rule.</para>
    /// <para>When to use: Used when production is on.</para>
    /// <para>Expected outcome: Five paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Full,
}

/// <summary>The facts that choose which rule clauses a strategic prompt prints.</summary>
/// <remarks>
/// <para>Purpose: Keeps the combat paragraph from teaching air, naval or missile rules that the seat cannot use.</para>
/// <para>When to use: Built by <see cref="SituationGates"/> for a briefing, or forced open by the rules tool.</para>
/// <para>Expected outcome: An immutable value. Clauses appear only when their gate is true. The battle rules read the same gates, with the battle gates below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rules">The rules of the loaded map, which give costs and urban minimums.</param>
/// <param name="Bonuses">The bonus levels of the match.</param>
public sealed record RuleTextGates(MapRules Rules, MatchBonuses Bonuses)
{
    /// <summary>The options of the match, which change prices.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the cost and upkeep texts quote what the match charges. Its bonuses can differ from <see cref="Bonuses"/>: a rules lookup shows the weather rule with the weather bonus off, so the attrition text reads the match's own level here.</para>
    /// <para>When to use: By the texts that name a price.</para>
    /// <para>Expected outcome: The settings of the match that the prompt is for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchSettings Settings { get; init; }

    /// <summary>Gets the map ID, which sets the odds of weather attrition.</summary>
    /// <remarks>
    /// <para>Purpose: A turn is a month on the global map and a week on a regional one.</para>
    /// <para>When to use: By the attrition rule.</para>
    /// <para>Expected outcome: A map ID of the catalog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string MapId { get; init; }

    /// <summary>Whether the seat has an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Air employment and the air-strike wording apply only when a unit could use them.</para>
    /// <para>When to use: Set from the seat's units.</para>
    /// <para>Expected outcome: False leaves out the air rules and the air type on the stats line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasAirUnits { get; init; }

    /// <summary>Whether the seat has a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: The naval rules apply only when a unit could use them.</para>
    /// <para>When to use: Set from the seat's units.</para>
    /// <para>Expected outcome: False leaves out the naval clause, unless a naval unit can still be built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasNavalUnits { get; init; }

    /// <summary>Whether the seat has a missile.</summary>
    /// <remarks>
    /// <para>Purpose: The missile rules apply only when a missile exists or can be built.</para>
    /// <para>When to use: Set from the seat's units.</para>
    /// <para>Expected outcome: False leaves out the launch rules.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasMissileUnits { get; init; }

    /// <summary>Whether a controlled hex can still queue a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no ship still needs the naval rules before it builds one.</para>
    /// <para>When to use: Set from the seat's build capabilities.</para>
    /// <para>Expected outcome: The naval clause prints when this is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanBuildNaval { get; init; }

    /// <summary>Whether a controlled hex can still queue a missile.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no missile still needs the build sentence.</para>
    /// <para>When to use: Set from the seat's build capabilities.</para>
    /// <para>Expected outcome: The missile build sentence prints when this is true and the seat has no missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanBuildMissile { get; init; }

    /// <summary>Whether standing orders can be issued.</summary>
    /// <remarks>
    /// <para>Purpose: Hold fire exists only as a standing order, and a march becomes a standing march only with them.</para>
    /// <para>When to use: Set from the tools offered.</para>
    /// <para>Expected outcome: False omits the hold-fire section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OrdersEnabled { get; init; }

    /// <summary>Whether the casualty order names missiles.</summary>
    /// <remarks>
    /// <para>Purpose: A prompt for a roster with no missile need not say they are hit last.</para>
    /// <para>When to use: Set from the units known to the seat.</para>
    /// <para>Expected outcome: True prints the missile sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeMissileCasualty { get; init; } = true;

    /// <summary>Whether the fortification rule prints.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no production and no fortification need not teach it.</para>
    /// <para>When to use: Set from production and the infrastructure the seat knows.</para>
    /// <para>Expected outcome: True prints the rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeFortificationRule { get; init; } = true;

    /// <summary>Whether the weather rule names the air-strike penalty.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no air unit need not read it.</para>
    /// <para>When to use: Set from the seat's units.</para>
    /// <para>Expected outcome: True adds the air-strike sentence to the weather rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeWeatherAirSentence { get; init; } = true;

    /// <summary>Text added after the ranged target choice.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing offers a tool that picks the best target only when it has no table.</para>
    /// <para>When to use: Set when the estimate tool is offered and no briefing is.</para>
    /// <para>Expected outcome: Empty, or a parenthesis of advice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string RangedTargetHint { get; init; } = string.Empty;

    /// <summary>Text added to the naval rules.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a naval unit how to approach a land target.</para>
    /// <para>When to use: Set when the seat has a ship and the planning tools.</para>
    /// <para>Expected outcome: Empty, or one sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string NavalPlanRouteHint { get; init; } = string.Empty;

    /// <summary>Text added to the combat paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how to read the assessment tool.</para>
    /// <para>When to use: Set when that tool is offered and no briefing is.</para>
    /// <para>Expected outcome: Empty, or a few sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string ExtraCombatText { get; init; } = string.Empty;

    /// <summary>The paragraphs of the production rules.</summary>
    /// <remarks>
    /// <para>Purpose: Production is taught only when the seat can queue it.</para>
    /// <para>When to use: Built by <see cref="GameRuleText.ProductionRuleParagraphs"/> when production is on.</para>
    /// <para>Expected outcome: Empty when production is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> ProductionRules { get; init; } = [];

    /// <summary>How much of the mercenary rules prints.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="MercenaryRuleLevel"/>.</para>
    /// <para>When to use: Set from the tools offered and the units held.</para>
    /// <para>Expected outcome: A level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MercenaryRuleLevel MercenaryRule { get; init; }

    /// <summary>Whether a battle holds a fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: A battle prompt names fortifications only when a cell is fortified.</para>
    /// <para>When to use: Set for a battle prompt.</para>
    /// <para>Expected outcome: False leaves out the fortification rule of a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFortifiedCells { get; init; }

    /// <summary>Whether the battle rules name armor's terrain bonus entry.</summary>
    /// <remarks>
    /// <para>Purpose: The entry matters only when armor may use it.</para>
    /// <para>When to use: Set for a battle prompt.</para>
    /// <para>Expected outcome: True adds the terrain bonus movement sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeArmorTerrainEntry { get; init; } = true;

    /// <summary>Whether the battle range rule names the mountain line of sight.</summary>
    /// <remarks>
    /// <para>Purpose: The sentence matters only when a mountain can block a shot.</para>
    /// <para>When to use: Set for a battle prompt.</para>
    /// <para>Expected outcome: True adds the mountain sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeMountainLineOfSight { get; init; } = true;

    /// <summary>The unit types that stand in the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The battle combat line lists only these types.</para>
    /// <para>When to use: Set for a battle prompt.</para>
    /// <para>Expected outcome: Empty lists every type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgentWars.Core.Units.UnitType> TacticalTypesPresent { get; init; } = [];

    /// <summary>The line that points to the rules tool.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that has the tool is told which topics exist.</para>
    /// <para>When to use: Set when the rules tool is offered.</para>
    /// <para>Expected outcome: Empty, or one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string RulesPointer { get; init; } = string.Empty;
}
