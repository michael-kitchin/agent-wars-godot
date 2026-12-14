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
    /// <summary>An empty set of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: Stands for "no unit is held by an operation" and "no unit has an air-strike row" in the calls under test.</para>
    /// <para>When to use: As the argument of the flag, table and rule calls that take a set of IDs.</para>
    /// <para>Expected outcome: A set with no members. It is never changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlySet<string> NoIds = new HashSet<string>();

    /// <summary>The hex codes of the shared test map.</summary>
    /// <remarks>
    /// <para>Purpose: Every hand-made assessment needs codes to read its position strings, and building them again for each one is not needed.</para>
    /// <para>When to use: By the assessment helper and by the tests that build their own assessments.</para>
    /// <para>Expected outcome: A fresh code table of the test map for each read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MapCodes Codes => MapCodes.For(TestMaps.Create());

    /// <summary>Builds the assessment of one unit with one nearby enemy and one threat.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each test set only the facts that its rule reads, such as the type, the order, the distance, the threat severity and whether an attack is legal.</para>
    /// <para>When to use: By the tests of the attention flags, the status table and the unit rules.</para>
    /// <para>Expected outcome: An assessment of the unit at hex "AA" with a movement budget of 1, enemy "hum-1" last seen on turn 3, and one threat from that enemy. A legal ranged attack on the enemy is listed only when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit ID.</param>
    /// <param name="type">The unit type, such as armor, air or missile.</param>
    /// <param name="order">The standing order, or null for none. It is copied.</param>
    /// <param name="distance">The hex and grid distance to the enemy.</param>
    /// <param name="turns">The estimated turns for the enemy to reach the unit, or null.</param>
    /// <param name="ranged">Whether the enemy is in ranged range.</param>
    /// <param name="severity">The severity of the threat.</param>
    /// <param name="attack">Whether the unit has a legal ranged attack on the enemy this turn.</param>
    /// <param name="melee">Whether the enemy is in melee range.</param>
    private static UnitAssessment Assess(string id, string type, JsonObject? order, double distance, double? turns, bool ranged, string severity, bool attack, bool melee = false) => new(id, new JsonObject
    {
        ["status"] = "ok",
        ["unit"] = new JsonObject { ["unitId"] = id, ["type"] = type, ["position"] = "AA", ["movementBudget"] = 1, ["currentStandingOrder"] = order?.DeepClone() },
        ["nearbyEnemies"] = new JsonArray(new JsonObject { ["unitId"] = "hum-1", ["hexDistance"] = distance, ["gridDistance"] = distance, ["estimatedTurnsToReach"] = turns, ["inRangedRange"] = ranged, ["inMeleeRange"] = melee, ["confidence"] = "current", ["lastSeen"] = 3 }),
        ["threats"] = new JsonArray(new JsonObject { ["description"] = "x", ["severity"] = severity, ["sourceUnit"] = "hum-1" }),
        ["canAttackThisTurn"] = attack ? new JsonArray(new JsonObject { ["unitId"] = "hum-1", ["attackType"] = "ranged", ["reason"] = string.Empty }) : new JsonArray(),
    }, Codes);

    /// <summary>With standing orders off, seven threatened units give five bullets, all for the critical threats.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the cap of five bullets and the rule that critical threats rank ahead of moderate ones.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Five bullets that all mention a critical threat, and no mention of the moderate infantry unit that came last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>With standing orders on, the bullet about units that can shoot keeps a place even when five other units can close on the enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the reserved slot of the armed-units bullet, which would otherwise be pushed out of the cap by the closer bullets.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Five bullets, exactly one about a legal attack, and it is the last and names the shooting naval unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>The bullet about units that can shoot mentions air strikes only when an air unit is one of them.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the wording that depends on the unit type, so ground commanders are not told about air strikes they cannot make.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The text for an armor unit says "this turn" and has no "air-strike". The text for an air unit has "air-strike".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheArmedBulletNamesAirStrikesOnlyWhenAnAirUnitShoots()
    {
        string armor = AttentionFlags.Build([Assess("opp-armor-1", "armor", null, 1, null, true, "moderate", true)], false, null, NoIds, NoIds);
        Assert.Contains("this turn", armor, StringComparison.Ordinal);
        Assert.DoesNotContain("air-strike", armor, StringComparison.Ordinal);
        string air = AttentionFlags.Build([Assess("opp-air-1", "air", null, 1, null, true, "moderate", true)], false, null, NoIds, NoIds);
        Assert.Contains("air-strike", air, StringComparison.Ordinal);
    }

    /// <summary>An armor unit whose only attack is a melee in its own hex is left out of the ranged list and named in a warning.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the wording of the armed-units bullet for a unit that is already in contact, since a ranged order would be refused.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The bullet counts five units, lists t2 to shoot with, tells the commander not to order a ranged attack for t1, and ends with "3 more marked Action needed = yes".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>With no assessments the attention flags say "None."</summary>
    /// <remarks>
    /// <para>Purpose: Pins the text of an empty attention list, which the prompt shows in place of bullets.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The flags text is exactly "None."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoThreatsGiveNone()
    {
        Assert.Equal("None.", AttentionFlags.Build([], true, null, NoIds, NoIds));
    }

    /// <summary>A missile never needs action, even with a critical threat and a legal attack.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the first rule of the needs-action check, because a missile is launched by a separate order and not commanded as a unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The check returns false for a missile with both conditions set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileNeverNeedsAction()
    {
        Assert.False(UnitRules.NeedsAction(Assess("m1", "missile", null, 1, null, true, "critical", true), true, true, NoIds));
    }

    /// <summary>A unit on a march en route with only a low threat is shown as "no (quiet)" in the status table.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the Action needed cell for an order in good standing, and the header and the nearest enemy cell of the table.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The row has "low" and "no (quiet)", the table starts with the six column headers, and the enemy reads "hum-1 @ 3 (current, seen t3)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWithAnOrderInGoodStandingIsQuiet()
    {
        UnitAssessment quiet = Assess("a1-i1", "infantry", new JsonObject { ["type"] = "march", ["status"] = "en_route", ["destination"] = "AA" }, 3, 3, false, "low", false);
        string table = UnitStatusTable.Build([quiet], true, MatchBonuses.Off, null, NoIds);
        Assert.Contains("| low | no (quiet) |", table, StringComparison.Ordinal);
        Assert.StartsWith("| Unit ID | Type | Hex | Nearest enemy + distance | Threat severity | Action needed |", table, StringComparison.Ordinal);
        Assert.Contains("hum-1 @ 3 (current, seen t3)", table, StringComparison.Ordinal);
    }

    /// <summary>A status table with no assessments ends with "(No AI units)".</summary>
    /// <remarks>
    /// <para>Purpose: Pins the text for a seat that has lost every unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The table text ends with a new line and "(No AI units)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmptyTableSaysThereAreNoUnits()
    {
        Assert.EndsWith("\n(No AI units)", UnitStatusTable.Build([], true, MatchBonuses.Off, null, NoIds), StringComparison.Ordinal);
    }

    /// <summary>Each kind of callback subscription is written as its event name and the arguments that event takes.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the line format of the Active Callbacks table for every event kind, the empty table, the unfiltered infrastructure case and the fallback for an unknown event.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: An empty list gives "None." in the first row. Turns add the firing turn, and the unit, side, severity, hex and target type events show their filters. A custom event shows its raw arguments.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
