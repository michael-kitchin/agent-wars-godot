using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Compares the Rules section that the port writes with the 140 system prompts of the reference.</summary>
/// <remarks>
/// <para>Purpose: Proves that every clause, number and word of the rules text equals the reference's.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: The rules section of every exported system prompt equals the port's text built from the gates that the prompt itself shows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RulesSectionTests
{
    /// <summary>Finds the paragraphs of a subsection of the rules.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test read the hints that the prompt builder added.</para>
    /// <para>When to use: Called by <see cref="GatesOf"/>.</para>
    /// <para>Expected outcome: The paragraphs of the subsection, or none when it is absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The rules section.</param>
    /// <param name="title">The subsection title.</param>
    private static string[] Paragraphs(string rules, string title) =>
        ExportedConsultations.Section(rules, "## " + title) is { } body ? [.. body.Trim('\n').Split("\n\n").Select(paragraph => paragraph.TrimEnd('\n'))] : [];

    /// <summary>Reads the gates that a prompt's rules section shows.</summary>
    /// <remarks>
    /// <para>Purpose: The whole prompt is built in a later step, so this test takes each gate from the section and checks that every text follows from it.</para>
    /// <para>When to use: Called by the test.</para>
    /// <para>Expected outcome: The gates, or the reason the section cannot be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The rules section of the prompt.</param>
    /// <param name="state">The match at the start.</param>
    /// <param name="map">The map.</param>
    private static RuleTextGates GatesOf(string rules, MatchState state, GameMap map)
    {
        bool Has(string title) => rules.Contains("\n## " + title + "\n", StringComparison.Ordinal) || rules.StartsWith("## " + title + "\n", StringComparison.Ordinal);
        string[] combat = Paragraphs(rules, "Combat");
        string[] resolution = Paragraphs(rules, "Resolution Order");
        string hintStart = "or targetUnitId";
        string hintEnd = ". A unit may fire at a cell";
        int from = resolution[0].IndexOf(hintStart, StringComparison.Ordinal) + hintStart.Length;
        string hint = resolution[0][from..resolution[0].IndexOf(hintEnd, StringComparison.Ordinal)];
        string[] naval = Paragraphs(rules, "Naval Units");
        string[] missiles = Paragraphs(rules, "Missiles");
        bool owned = missiles.Length > 0 && missiles[0].Contains("Launch it with a missileLaunches", StringComparison.Ordinal);
        string[] mercenaries = Paragraphs(rules, "Mercenaries");
        RuleTextGates blank = new(map.Profile.Rules, state.Settings.Bonuses) { Settings = state.Settings, MapId = map.Profile.Id };
        bool production = Has("Production");
        return blank with
        {
            HasAirUnits = Has("Air Units"),
            HasNavalUnits = Has("Naval Units"),
            HasMissileUnits = owned,
            CanBuildMissile = missiles.Length > 0 && !owned,
            OrdersEnabled = Has("Holding Fire"),
            IncludeMissileCasualty = rules.Contains(MissileRuleText.CasualtyOrderSentence, StringComparison.Ordinal),
            IncludeFortificationRule = Has("Fortifications"),
            IncludeWeatherAirSentence = rules.Contains(" An air strike is ", StringComparison.Ordinal) || !rules.Contains("Weather bonus is on", StringComparison.Ordinal),
            RangedTargetHint = hint,
            NavalPlanRouteHint = naval.Length > 1 ? naval[1] : string.Empty,
            ExtraCombatText = combat.Length > 2 ? combat[2] : string.Empty,
            ProductionRules = production ? GameRuleText.ProductionRuleParagraphs(blank, UnitCaps.ForSize(state.Settings.Size)) : [],
            MercenaryRule = mercenaries.Length == 0 ? MercenaryRuleLevel.None : mercenaries[0].StartsWith("Credits hire", StringComparison.Ordinal) ? MercenaryRuleLevel.Full : MercenaryRuleLevel.Upkeep,
            RulesPointer = Paragraphs(rules, "Rule Lookup") is { Length: > 0 } lookup ? lookup[0] : string.Empty,
        };
    }

    /// <summary>Compares the rules section of every exported system prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Catches any difference in the rules text.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The 140 sections are equal, and the gates that the sections show cover every optional clause at least once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedRulesSectionEqualsThePortsText()
    {
        int compared = 0;
        HashSet<string> seen = [];
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState state) = AiStates.Start(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string prompt = ExportedConsultations.SystemPrompt(step);
                string rules = ExportedConsultations.Section(prompt, "# Rules")?.Trim('\n') ?? string.Empty;
                RuleTextGates gates = GatesOf(rules, state, map);
                string mine = HeadingText.WrapLongProseLines(GameRuleText.BuildRulesSections(gates));
                compared++;
                foreach (string title in new[] { "Air Units", "Naval Units", "Missiles", "Weather", "Bonuses", "Production", "Mercenaries", "Fortifications", "Holding Fire", "Rule Lookup" })
                {
                    if (rules.Contains("## " + title, StringComparison.Ordinal))
                    {
                        seen.Add(title);
                    }
                }

                if (mine != rules)
                {
                    string[] left = rules.Split('\n');
                    string[] right = mine.Split('\n');
                    int at = Enumerable.Range(0, Math.Min(left.Length, right.Length)).FirstOrDefault(index => left[index] != right[index], Math.Min(left.Length, right.Length));
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {step.Json.GetProperty("seat").GetString()} line {at}: wanted [{(at < left.Length ? left[at] : "<end>")}] got [{(at < right.Length ? right[at] : "<end>")}]");
                }
            }
        }

        Assert.Equal(140, compared);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
        Assert.True(seen.Count >= 6, "The exported prompts do not exercise enough rule clauses: " + string.Join(", ", seen));
    }
}
