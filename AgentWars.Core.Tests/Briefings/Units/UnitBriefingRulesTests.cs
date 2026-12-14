using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Memories;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Units;

/// <summary>Pins the rules of the unit sections with hand-made assessments.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic cases of the reference tests of the attention flags, the status table and the callbacks table.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitBriefingRulesTests
{
    private static readonly IReadOnlySet<string> NoIds = new HashSet<string>();

    private static MapCodes Codes => MapCodes.For(TestMaps.Create());

    private static UnitAssessment Assess(string id, string type, JsonObject? order, double distance, double? turns, bool ranged, string severity, bool attack, bool melee = false) => new(id, new JsonObject
    {
        ["status"] = "ok",
        ["unit"] = new JsonObject { ["unitId"] = id, ["type"] = type, ["position"] = "AA", ["movementBudget"] = 1, ["currentStandingOrder"] = order?.DeepClone() },
        ["nearbyEnemies"] = new JsonArray(new JsonObject { ["unitId"] = "hum-1", ["hexDistance"] = distance, ["gridDistance"] = distance, ["estimatedTurnsToReach"] = turns, ["inRangedRange"] = ranged, ["inMeleeRange"] = melee, ["confidence"] = "current", ["lastSeen"] = 3 }),
        ["threats"] = new JsonArray(new JsonObject { ["description"] = "x", ["severity"] = severity, ["sourceUnit"] = "hum-1" }),
        ["canAttackThisTurn"] = attack ? new JsonArray(new JsonObject { ["unitId"] = "hum-1", ["attackType"] = "ranged", ["reason"] = string.Empty }) : new JsonArray(),
    }, Codes);

    [Fact]
    public void WithoutOrdersTheBulletsAreCappedAtFiveAndCriticalComesFirst()
    {
        List<UnitAssessment> all = [.. Enumerable.Range(0, 6).Select(index => Assess($"opp-crit-{index}", "armor", null, 1, null, true, "critical", false, true))];
        all.Add(Assess("opp-mod-0", "infantry", null, 2, null, true, "moderate", false));
        string flags = AttentionFlags.Build(all, false, null, NoIds, NoIds);
        string[] bullets = [.. flags.Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal))];
        Assert.Equal(5, bullets.Length);
        Assert.All(bullets, bullet => Assert.Contains("critical threat", bullet, StringComparison.Ordinal));
        Assert.DoesNotContain("opp-mod-0", flags, StringComparison.Ordinal);
    }

    [Fact]
    public void TheArmedUnitsBulletKeepsItsSlotWhenClosersFillTheCap()
    {
        JsonObject march = new() { ["orderType"] = "march", ["status"] = "en_route" };
        List<UnitAssessment> all = [.. Enumerable.Range(0, 5).Select(index => Assess($"opp-closer-{index}", "armor", march, 2, 1, false, "critical", false))];
        all.Add(Assess("opp-shooter", "naval", new JsonObject { ["orderType"] = "defend", ["status"] = "holding" }, 2, 1, true, "critical", true));
        string[] bullets = [.. AttentionFlags.Build(all, true, null, NoIds, NoIds).Split('\n').Where(line => line.StartsWith("- ", StringComparison.Ordinal))];
        Assert.Equal(5, bullets.Length);
        Assert.Single(bullets, bullet => bullet.Contains("legal attack", StringComparison.Ordinal));
        Assert.Contains("opp-shooter", bullets[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void TheArmedBulletNamesAirStrikesOnlyWhenAnAirUnitShoots()
    {
        string armor = AttentionFlags.Build([Assess("opp-armor-1", "armor", null, 1, null, true, "moderate", true)], false, null, NoIds, NoIds);
        Assert.Contains("this turn", armor, StringComparison.Ordinal);
        Assert.DoesNotContain("air-strike", armor, StringComparison.Ordinal);
        string air = AttentionFlags.Build([Assess("opp-air-1", "air", null, 1, null, true, "moderate", true)], false, null, NoIds, NoIds);
        Assert.Contains("air-strike", air, StringComparison.Ordinal);
    }

    [Fact]
    public void AMeleeOnlyArmorUnitIsToldNotToOrderARangedAttack()
    {
        UnitAssessment tank = new("t1", new JsonObject
        {
            ["unit"] = new JsonObject { ["type"] = "armor" },
            ["canAttackThisTurn"] = new JsonArray(new JsonObject { ["attackType"] = "melee" }),
        }, Codes);
        string text = ArmedUnitsText.Bullet(["t1", "t2"], 3, new Dictionary<string, UnitAssessment> { ["t1"] = tank }, false);
        Assert.Equal("5 unit(s) have a legal attack this turn — copy a Best Options ranged row for each and do not invent a target: t2; do not order a ranged_attack for t1, they are already in contact, and melee resolves if they stay, and 3 more marked Action needed = yes.", text);
    }

    [Fact]
    public void NoThreatsGiveNone()
    {
        Assert.Equal("None.", AttentionFlags.Build([], true, null, NoIds, NoIds));
    }

    [Fact]
    public void AMissileNeverNeedsAction()
    {
        Assert.False(UnitRules.NeedsAction(Assess("m1", "missile", null, 1, null, true, "critical", true), true, true, NoIds));
    }

    [Fact]
    public void ARowWithAnOrderInGoodStandingIsQuiet()
    {
        UnitAssessment quiet = Assess("a1-i1", "infantry", new JsonObject { ["type"] = "march", ["status"] = "en_route", ["destination"] = "AA" }, 3, 3, false, "low", false);
        string table = UnitStatusTable.Build([quiet], true, MatchBonuses.Off, null, NoIds);
        Assert.Contains("| low | no (quiet) |", table, StringComparison.Ordinal);
        Assert.StartsWith("| Unit ID | Type | Hex | Nearest enemy + distance | Threat severity | Action needed |", table, StringComparison.Ordinal);
        Assert.Contains("hum-1 @ 3 (current, seen t3)", table, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyTableSaysThereAreNoUnits()
    {
        Assert.EndsWith("\n(No AI units)", UnitStatusTable.Build([], true, MatchBonuses.Off, null, NoIds), StringComparison.Ordinal);
    }

    [Fact]
    public void CallbackLinesFollowTheEvent()
    {
        MapCodes codes = Codes;
        Assert.Equal("| — | None. |", ActiveCallbacksSection.Build([], codes).Split('\n')[2]);
        Assert.Equal("turns(3) → fires turn 7", ActiveCallbacksSection.Line(new CallbackSubscription("turns", "{\"n\":3}", 4), codes));
        Assert.Equal("unit_arrived(a2-a2)", ActiveCallbacksSection.Line(new CallbackSubscription("unit_arrived", "{\"unitId\":\"a2-a2\"}", 1), codes));
        Assert.Equal("unit_destroyed(own)", ActiveCallbacksSection.Line(new CallbackSubscription("unit_destroyed", "{\"side\":\"own\"}", 1), codes));
        Assert.Equal("threat_escalation(a1-i1, critical)", ActiveCallbacksSection.Line(new CallbackSubscription("threat_escalation", "{\"unitId\":\"a1-i1\",\"severity\":\"critical\"}", 1), codes));
        Assert.Equal("territory_changed(AA)", ActiveCallbacksSection.Line(new CallbackSubscription("territory_changed", "{\"hexId\":\"AA\"}", 1), codes));
        Assert.Equal("infrastructure_destroyed(urban)", ActiveCallbacksSection.Line(new CallbackSubscription("infrastructure_destroyed", "{\"targetType\":\"urban\"}", 1), codes));
        Assert.StartsWith("unfiltered (any targetType, any hex)", ActiveCallbacksSection.Line(new CallbackSubscription("infrastructure_destroyed", "{}", 1), codes), StringComparison.Ordinal);
        Assert.Equal("custom({\"a\":1})", ActiveCallbacksSection.Line(new CallbackSubscription("custom", "{\"a\":1}", 1), codes));
    }
}
