using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Checks the rule texts of a strategic prompt.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of the combat, bonus, weather, cover, movement and production rule texts, with their exact wording.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: Every wording equals the reference's. The tactical battle wording is compared with the recorded battle prompts by <c>ExportedBattleSystemPromptTests</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GameRuleTextTests
{
    /// <summary>Builds gates for the global map with every bonus off.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same starting point.</para>
    /// <para>When to use: Called by the tests.</para>
    /// <para>Expected outcome: Gates that a test changes with <c>with</c> or an initializer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bonuses">The bonus levels, or null for none.</param>
    private static RuleTextGates Gates(MatchBonuses? bonuses = null) => new(MapCatalog.Global.Rules, bonuses ?? MatchBonuses.Off) { Settings = PlainSettings.Off, MapId = MapCatalog.GlobalId };

    /// <summary>Builds bonuses with only one level on.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: Called by the tests.</para>
    /// <para>Expected outcome: Bonuses with the given levels and the rest off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin level.</param>
    /// <param name="weather">The weather level.</param>
    /// <param name="tech">The tech level.</param>
    private static MatchBonuses Levels(BonusLevel origin = BonusLevel.Off, BonusLevel weather = BonusLevel.Off, BonusLevel tech = BonusLevel.Off) =>
        new(origin, BonusLevel.Off, weather, tech, 1);

    /// <summary>Checks that the resolution rule names every stage in engine order.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a stage that is missing or out of order.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The stages appear in order and nothing denies production.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheResolutionOrderNamesEveryStageInEngineOrder()
    {
        string text = GameRuleText.ResolutionOrder().ToLowerInvariant();
        int from = 0;
        foreach (string stage in new[] { "embark", "missile launches", "air strikes", "air drops", "ranged", "movement", "ferry", "cargo sync", "melee" })
        {
            int at = text.IndexOf(stage, from, StringComparison.Ordinal);
            Assert.True(at >= 0, $"{stage} is missing after position {from}");
            from = at + stage.Length;
        }

        Assert.DoesNotContain("no production", text, StringComparison.Ordinal);
    }

    /// <summary>Checks the casualty rule.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the hit order.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The lowest defense goes first, the type order is listed and the missile sentence ends the rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCasualtyRuleUsesTheLowestDefenseAndTheTypeOrder()
    {
        string text = GameRuleText.CasualtySort(true);
        Assert.Contains("lowest-defense", text, StringComparison.Ordinal);
        Assert.Contains("infantry, armor, naval, air", text, StringComparison.Ordinal);
        Assert.EndsWith(MissileRuleText.CasualtyOrderSentence, text, StringComparison.Ordinal);
        Assert.DoesNotContain("hit last", GameRuleText.CasualtySort(false), StringComparison.Ordinal);
    }

    /// <summary>Checks the origin bonus wording at both levels.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the sentences or the amounts.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Null with the bonus off, the exact text at low with air, and 4 at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOriginBonusKeepsItsWordingAndAmounts()
    {
        Assert.Null(GameRuleText.OriginBonus(Gates()));
        Assert.Equal(
            "Origin bonus is on: a unit in a hex in the area where it was built adds 2 to every attack or defense value it rolls there, including ranged fire, return fire, melee, and air-strike counter-fire. " +
            "That area is its birth country in a global game and its origin area in a regional game. " +
            "An air unit qualifies by the hex of its base, whatever it strikes. " +
            "Casualty order still uses the printed defense values.",
            GameRuleText.OriginBonus(Gates(Levels(origin: BonusLevel.Low)) with { HasAirUnits = true }));
        Assert.StartsWith(
            "Origin bonus is on: a unit in a hex in the area where it was built adds 4 to every attack",
            GameRuleText.OriginBonus(Gates(Levels(origin: BonusLevel.High))),
            StringComparison.Ordinal);
    }

    /// <summary>Checks the weather rule at both levels.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the wording, the lists or the penalties.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The exact text at low and at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWeatherRuleKeepsItsWording()
    {
        string head = "Weather bonus is on: the date is on the turn line, weather changes when that date enters a new month, and every beat of a battle shares the enclosing hex's weather.\n\n";
        string tail = "None of these penalties applies to a unit tagged for that weather; a tag is earned by the birth hex. Weather does not change defense, melee, or casualty order.\n\n" +
            "The Unit Status Weather column names the weather where that unit stands. Birth tags, when the unit has any, follow in parentheses.";
        Assert.Null(EnvironmentRuleText.Weather(BonusLevel.Off, true));
        Assert.Equal(
            head +
            "Armor strategic movement is 1 in snow or rain, and naval strategic movement is 1 in snow. " +
            "In battle, armor's point budget is 2 in snow or rain and naval's is 2 in snow; infantry pays 2 to enter open ground in snow or rain.\n\n" +
            "A strategic ferry into snow is 2 hexes.\n\n" +
            "Armor ranged attack is 3 lower in snow or heat, including return fire and air-strike counter-fire. An air strike is 3 lower once when its base or its target is snow, rain, or heat the unit lacks.\n\n" + tail,
            EnvironmentRuleText.Weather(BonusLevel.Low, true));
        Assert.Equal(
            head +
            "Armor strategic movement is 1 in snow, rain, or heat, and naval strategic movement is 1 in snow or rain. " +
            "In battle, armor's point budget is 1 in snow, rain, or heat and naval's is 1 in snow or rain; infantry pays 2 to enter open ground in snow or rain.\n\n" +
            "A strategic ferry into snow is 2 hexes.\n\n" +
            "Armor ranged attack is 5 lower in snow or heat, including return fire and air-strike counter-fire. An air strike is 5 lower once when its base or its target is snow, rain, or heat the unit lacks.\n\n" + tail,
            EnvironmentRuleText.Weather(BonusLevel.High, true));
        Assert.DoesNotContain("An air strike is", EnvironmentRuleText.Weather(BonusLevel.Low, false), StringComparison.Ordinal);
    }

    /// <summary>Checks the movement budget rule.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the budgets or the standing march sentence.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The budgets of the engine, air never marches, and the ending depends on standing orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMovementBudgetQuotesTheEngineBudgets()
    {
        string withOrders = GameRuleText.MovementBudget(true);
        Assert.Contains("Movement budgets in clear weather: 1 cell for infantry, 2 for armor and naval, and air never marches.", withOrders, StringComparison.Ordinal);
        Assert.Contains("Armor that enters a rugged, arctic, or city hex ends its move there", withOrders, StringComparison.Ordinal);
        Assert.Contains("A longer route continues on the next turn, and the turn count includes that halt", withOrders, StringComparison.Ordinal);
        Assert.Contains("becomes a standing march to that hex", withOrders, StringComparison.Ordinal);
        Assert.Contains("dropped, not shortened to the first step", GameRuleText.MovementBudget(false), StringComparison.Ordinal);
        Assert.DoesNotContain("urban or rubble", withOrders, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Checks the short rules.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the stacking, hold fire and staleness wording.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Each text names what the reference's test looks for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheShortRulesNameWhatTheyTeach()
    {
        string stacking = GameRuleText.DestinationOccupancy();
        Assert.Contains("stack", stacking, StringComparison.Ordinal);
        Assert.Contains("stay-put", stacking, StringComparison.Ordinal);
        Assert.Contains("leaving this period", stacking, StringComparison.Ordinal);
        Assert.Contains("move/melee", stacking, StringComparison.Ordinal);
        string hold = GameRuleText.HoldFire();
        Assert.Contains("suppresses automatic engagement", hold, StringComparison.Ordinal);
        Assert.Contains("until replaced", hold, StringComparison.Ordinal);
        Assert.Contains("Leaving a unit without an attack is not the same", hold, StringComparison.Ordinal);
        Assert.Contains("older than 2 turns", GameRuleText.IntelStaleness(), StringComparison.Ordinal);
        Assert.Equal("Infantry has no strategic ranged_attack (melee only); use movement and melee.", GameRuleText.RangedReach());
    }

    /// <summary>Checks the combat statistics line.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the die, the floor, the cap or the types listed.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The line starts as the reference's does, and air is listed only with an air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCombatStatsLineStatesTheDieTheFloorAndTheCap()
    {
        Assert.StartsWith(
            "Combat: d20 per shot — an attack hits on a roll at or below its attack value and a defensive melee roll hits at or below its defense value, after the changes below. Penalties and cover never lower an attack value below 2 before bonuses, and no value exceeds 17. infantry: 3 attack / 7 defense",
            GameRuleText.CombatStatsLine(false),
            StringComparison.Ordinal);
        Assert.DoesNotContain("air: ", GameRuleText.CombatStatsLine(false), StringComparison.Ordinal);
        Assert.Contains("air: 10 attack / 3 defense, range 3", GameRuleText.CombatStatsLine(true), StringComparison.Ordinal);
        Assert.DoesNotContain("missile", GameRuleText.CombatStatsLine(true), StringComparison.Ordinal);
    }

    /// <summary>Checks the production cost line.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to a price or a prerequisite.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The costs of the global map, the airport and the sea access requirement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheProductionCostLineInterpolatesTheEngineCosts()
    {
        MapRules rules = MapCatalog.Global.Rules;
        string text = GameRuleText.ProductionCostLine(Gates());
        Assert.Contains($"infantry cost {rules.InfantryCost} (min urban 1)", text, StringComparison.Ordinal);
        Assert.Contains($"armor cost {rules.ArmorCost}", text, StringComparison.Ordinal);
        Assert.Contains($"naval cost {rules.NavalCost}", text, StringComparison.Ordinal);
        Assert.Contains("min seaports 1 + water or coast in or next to the hex", text, StringComparison.Ordinal);
        Assert.Contains("requires airport", text, StringComparison.Ordinal);
        Assert.Contains($"fortification cost {rules.InfantryCost} per city cell", text, StringComparison.Ordinal);
        Assert.EndsWith("(queue unitType \"credits\").", text, StringComparison.Ordinal);
    }

    /// <summary>Checks the terrain cover rule.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the wording or the grouping.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The exact text of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTerrainCoverRuleKeepsItsWording()
    {
        Assert.Equal(
            "Terrain cover: ranged fire at a hex whose main terrain is forest or mountain needs a roll 2 lower, or 1 lower for wetlands. " +
            "An air strike on units in a hex whose main terrain is forest needs a roll 1 lower. " +
            "Melee, return fire, anti-air fire, and strikes on infrastructure ignore cover. " +
            "A city hex uses the higher of its terrain cover and city cover in each column. " +
            "A rugged hex uses the higher of its terrain cover and rugged ground cover.",
            EnvironmentRuleText.TerrainCover());
    }

    /// <summary>Checks the tech bonus rule.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the levels or the urban minimum.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Nothing when off, the attack bonus at low, and the defense bonus too at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTechBonusNamesItsLevel()
    {
        Assert.DoesNotContain("tech bonus", GameRuleText.BuildRulesSections(Gates()), StringComparison.OrdinalIgnoreCase);
        string low = GameRuleText.BuildRulesSections(Gates(Levels(tech: BonusLevel.Low)));
        string high = GameRuleText.BuildRulesSections(Gates(Levels(tech: BonusLevel.High)));
        Assert.Contains("at least 21 urban cells", low, StringComparison.Ordinal);
        Assert.Contains("adds 2 to its attack", low, StringComparison.Ordinal);
        Assert.Contains("The tech bonus does not change defense", low, StringComparison.Ordinal);
        Assert.DoesNotContain("adds 2 to its attack and 2 to its defense", low, StringComparison.Ordinal);
        Assert.Contains("adds 2 to its attack and 2 to its defense", high, StringComparison.Ordinal);
        Assert.Contains("Casualty order still uses printed defense", high, StringComparison.Ordinal);
    }

    /// <summary>Checks the order of the cover and weather rules.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the section order.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The cover rule is always present and follows the weather rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCombatRulesStateCoverAfterTheWeatherRule()
    {
        string cover = EnvironmentRuleText.TerrainCover();
        Assert.Contains(cover, GameRuleText.BuildRulesSections(Gates()), StringComparison.Ordinal);
        RuleTextGates weatherOn = Gates(Levels(weather: BonusLevel.Low));
        string text = GameRuleText.BuildRulesSections(weatherOn);
        string weather = EnvironmentRuleText.Weather(BonusLevel.Low, true) ?? "\0";
        Assert.Contains(weather, text, StringComparison.Ordinal);
        Assert.True(text.IndexOf(cover, StringComparison.Ordinal) > text.IndexOf(weather, StringComparison.Ordinal));
        Assert.DoesNotContain("Weather bonus is on", GameRuleText.BuildRulesSections(Gates()), StringComparison.Ordinal);
    }

    /// <summary>Checks the naval and missile rules for a seat that can only build them.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a rule that is hidden from a seat that needs it.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The naval and missile subsections print, and the launch wording only with a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatCanBuildNavalOrAMissileSeesThoseRulesFirst()
    {
        Assert.Contains("## Naval Units", GameRuleText.BuildRulesSections(Gates() with { CanBuildNaval = true }), StringComparison.Ordinal);
        string built = GameRuleText.BuildRulesSections(Gates() with { CanBuildMissile = true });
        Assert.Contains("## Missiles", built, StringComparison.Ordinal);
        Assert.Contains("is built in a city", built, StringComparison.Ordinal);
        Assert.DoesNotContain("missileLaunches", built, StringComparison.Ordinal);
        string owned = GameRuleText.BuildRulesSections(Gates() with { HasMissileUnits = true });
        Assert.Contains("Launch it with a missileLaunches entry", owned, StringComparison.Ordinal);
        Assert.Contains("its own d20 roll is at or below the air unit's attack of 10", owned, StringComparison.Ordinal);
        Assert.DoesNotContain("missileLaunches", GameRuleText.BuildRulesSections(Gates()), StringComparison.Ordinal);
    }

    /// <summary>Checks the mercenary section.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to which paragraphs print.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The full rules, the upkeep paragraph only, or no section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMercenaryRulesStayInTheRulesSection()
    {
        string full = GameRuleText.BuildRulesSections(Gates() with { MercenaryRule = MercenaryRuleLevel.Full });
        Assert.Contains("## Mercenaries\n\nCredits hire mercenaries", full, StringComparison.Ordinal);
        string upkeep = GameRuleText.BuildRulesSections(Gates() with { MercenaryRule = MercenaryRuleLevel.Upkeep });
        Assert.Contains("## Mercenaries", upkeep, StringComparison.Ordinal);
        Assert.DoesNotContain("Credits hire mercenaries", upkeep, StringComparison.Ordinal);
        Assert.DoesNotContain("## Mercenaries", GameRuleText.BuildRulesSections(Gates()), StringComparison.Ordinal);
    }

    /// <summary>Checks the production paragraphs.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a change to the caps line or the paragraph count.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Five paragraphs with the caps of the size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheProductionRulesListTheDeploymentCaps()
    {
        System.Collections.Immutable.ImmutableArray<string> paragraphs = GameRuleText.ProductionRuleParagraphs(Gates(), UnitCaps.ForSize(GameSize.Small));
        Assert.Equal(5, paragraphs.Length);
        Assert.Equal("Deployment caps (per side): infantry 12, armor 8, naval 8, air 6, missile 2.", paragraphs[1]);
        Assert.Equal("Production progress/spawn resolves after Ready, after combat and control resolution.", paragraphs[4]);
    }

    /// <summary>Checks the rule gates of a briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Catches a clause that is turned off while it still applies.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The fortification rule follows production and known fortifications, and the missile sentence follows the roster.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RosterFactsTurnTheGatesOffOnlyWhenTheClauseCannotApply()
    {
        MapRules rules = MapCatalog.Global.Rules;
        CombatRuleGateInput none = new CombatRuleGateInput { Rules = rules, MapId = "global", Bonuses = MatchBonuses.Off, Settings = PlainSettings.Off, Units = [], HasFortifiedHexes = false, HasAirUnits = false, HasNavalUnits = false, HasMissileUnits = false, CanBuildNaval = false, CanBuildMissile = false, StandingOrdersIssuable = false, ProductionEnabled = false, RangedTargetHint = string.Empty };
        RuleTextGates unknown = SituationGates.For(none);
        Assert.True(unknown.IncludeMissileCasualty);
        Assert.True(unknown.IncludeWeatherAirSentence);
        Assert.False(unknown.IncludeFortificationRule);
        RuleTextGates infantry = SituationGates.For(none with { Units = [new GateUnit(UnitType.Infantry, true)] });
        Assert.False(infantry.IncludeMissileCasualty);
        Assert.False(infantry.IncludeWeatherAirSentence);
        Assert.True(SituationGates.For(none with { ProductionEnabled = true }).IncludeFortificationRule);
        Assert.True(SituationGates.For(none with { HasFortifiedHexes = true }).IncludeFortificationRule);
        Assert.True(SituationGates.For(none with { Units = [new GateUnit(UnitType.Missile, false)] }).IncludeMissileCasualty);
    }
}
