using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.CommanderTools;

/// <summary>The <c>rules</c> tool: the full text of one rule topic.</summary>
/// <remarks>
/// <para>Purpose: Lets a commander read a rule that the briefing leaves out.</para>
/// <para>When to use: Called when a model calls <c>rules</c>.</para>
/// <para>Expected outcome: An answer object that holds the topic's text, or an error that lists the topics.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RulesTool
{
    /// <summary>The topics of the tool, in the order the reference lists them.</summary>
    /// <remarks>
    /// <para>Purpose: The error and the pointer line name them.</para>
    /// <para>When to use: Used by the tool and the prompt.</para>
    /// <para>Expected outcome: Twelve names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> Topics { get; } =
    [
        "weather", "movement", "line-of-sight", "casualties", "stacking", "naval", "air", "fortifications", "missiles", "mercenaries", "resolution", "combat-stats",
    ];

    /// <summary>The line that points a commander to the tool.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a seat which topics exist.</para>
    /// <para>When to use: Added to the rules section when the tool is offered.</para>
    /// <para>Expected outcome: The reference's line with the topics.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string PointerLine { get; } = $"Call rules(topic) for a rule that is not printed above. Topics: {string.Join(", ", Topics)}.";

    /// <summary>Answers one call of the tool.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the text of a topic with every clause open, so the answer does not depend on the seat's roster.</para>
    /// <para>When to use: Called by the tool dispatcher.</para>
    /// <para>Expected outcome: An object with status ok, the topic and its text, or status error and a message. A bad or missing topic never throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="map">The profile of the loaded map.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="battle">True to answer with the battle form of each rule.</param>
    public static JsonObject Run(JsonNode? arguments, MapProfile map, MatchSettings settings, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(settings);
        MatchBonuses bonuses = settings.Bonuses;
        GameLog.Debug("Answering a rules call");
        string error = $"Unknown topic. Topics: {string.Join(", ", Topics)}.";
        string? topic = arguments is JsonObject fields && fields["topic"] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        if (topic is null)
        {
            return Error(error);
        }

        RuleTextGates gates = new(map.Rules, bonuses with { Weather = bonuses.Weather == BonusLevel.Off ? BonusLevel.Low : bonuses.Weather })
        {
            Settings = settings,
            MapId = map.Id,
            HasAirUnits = true,
            HasNavalUnits = true,
            HasMissileUnits = true,
            OrdersEnabled = true,
            IncludeMissileCasualty = true,
            IncludeFortificationRule = true,
            IncludeWeatherAirSentence = true,
        };
        string? body = TextOf(topic, gates, battle);
        return string.IsNullOrEmpty(body) ? Error(error) : new JsonObject { ["status"] = "ok", ["topic"] = topic, ["text"] = body };
    }

    /// <summary>Adds a rule of step losses to a topic's text, when it applies.</summary>
    /// <remarks>
    /// <para>Purpose: A topic reads as before with step losses off.</para>
    /// <para>When to use: For the topics that step losses add to.</para>
    /// <para>Expected outcome: The text alone, or both as two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The topic's text.</param>
    /// <param name="more">The added rule, or null.</param>
    private static string? With(string? text, string? more) => more is null ? text : $"{text}\n\n{more}";

    /// <summary>Builds an error answer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the answer's field order.</para>
    /// <para>When to use: Called by <see cref="Run"/>.</para>
    /// <para>Expected outcome: An object with status error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The error text.</param>
    private static JsonObject Error(string message) => new() { ["status"] = "error", ["error"] = message };

    /// <summary>Writes the text of one topic.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each topic to the builder that the briefing uses.</para>
    /// <para>When to use: Called by <see cref="Run"/>.</para>
    /// <para>Expected outcome: The text, or null for an unknown topic.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topic">The topic name.</param>
    /// <param name="gates">The gates with every clause open.</param>
    /// <param name="battle">True for the battle forms.</param>
    private static string? TextOf(string topic, RuleTextGates gates, bool battle) => battle ? BattleTextOf(topic, gates) : topic switch
    {
        "weather" => With(With(EnvironmentRuleText.Weather(gates.Bonuses.Weather, true), StrengthRuleText.Attrition(gates)), StrengthRuleText.Rank(gates)),
        "movement" => GameRuleText.MovementBudget(true),
        "line-of-sight" => GameRuleText.RangedReach(),
        "casualties" => With(With(GameRuleText.CasualtySort(true), StrengthRuleText.StepLosses(gates)), StrengthRuleText.Rank(gates)),
        "stacking" => GameRuleText.DestinationOccupancy(),
        "naval" => GameRuleText.NavalClause().Trim(),
        "air" => AirRuleText.Build(gates),
        "fortifications" => FortificationRuleText.Build(gates),
        "missiles" => MissileRuleText.Build(gates),
        "mercenaries" => MercenaryRuleText.Full(gates.Settings),
        "resolution" => GameRuleText.ResolutionOrder(),
        "combat-stats" => GameRuleText.CombatStatsLine(true),
        _ => null,
    };

    /// <summary>Writes the text of one topic for a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each topic to the tactical form of its builder.</para>
    /// <para>When to use: Called by <see cref="TextOf"/> in a battle.</para>
    /// <para>Expected outcome: The text, or null for an unknown topic.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topic">The topic name.</param>
    /// <param name="gates">The gates with every clause open.</param>
    private static string? BattleTextOf(string topic, RuleTextGates gates) => topic switch
    {
        "weather" => EnvironmentRuleText.Weather(gates.Bonuses.Weather, true, true),
        "movement" => BattleRuleText.MovementBudget(),
        "line-of-sight" => BattleRuleText.RangedReach(true),
        "casualties" => With(GameRuleText.CasualtySort(true), StrengthRuleText.BattleStepLosses(gates)),
        "stacking" => GameRuleText.DestinationOccupancy(),
        "naval" => BattleRuleText.NavalClause().Trim(),
        "air" => BattleRuleText.Air(gates),
        "fortifications" => BattleRuleText.Fortification(true, true),
        "missiles" => BattleRuleText.Missile(gates),
        "mercenaries" => MercenaryRuleText.Full(gates.Settings),
        "resolution" => BattleRuleText.ResolutionOrder(),
        "combat-stats" => BattleRuleText.CombatStatsLine(true, []),
        _ => null,
    };
}
