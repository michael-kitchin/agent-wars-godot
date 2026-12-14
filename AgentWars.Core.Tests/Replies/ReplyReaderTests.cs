using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Operations;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Reads replies the way the reference's parser does.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's order response tests: which text counts as the envelope, which rows are kept, and which reasons are given.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyReaderTests
{
    /// <summary>The three empty lists that most replies in this class end with.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test write only the fields it checks while still naming airStrikes, ferryOrders and callbacks.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A JSON fragment with empty airStrikes, ferryOrders and callbacks arrays, to splice in before the closing brace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Tail = "\"airStrikes\":[],\"ferryOrders\":[],\"callbacks\":[]";

    /// <summary>A null strategy is read as empty text and the reply is still accepted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a model that writes a null strategy does not lose the whole reply.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply is read, its strategy is the empty string and it holds no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANullStrategyAndOmittedOrdersAreAccepted()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"{{\"strategy\":null,\"orders\":[],{Tail}}}");

        Assert.NotNull(reply);
        Assert.Equal(string.Empty, reply.Strategy);
        Assert.Empty(reply.Orders);
    }

    /// <summary>A closing brace in the prose after the JSON object does not change what is read.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the search for the end of the object against text that follows it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply is read from the object between the lead-in line and the note, and its strategy is hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABraceInProseAfterTheObjectDoesNotBreakIt()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"Here you go:\n{{\"strategy\":\"hold\",\"orders\":[],{Tail}}}\nNote: brace }} may appear in prose after the object.");

        Assert.Equal("hold", reply?.Strategy);
    }

    /// <summary>An object whose orders field is text is skipped, and the later fenced object is read instead.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the reader tries each candidate in the text and does not stop at the first bad one.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The strategy of the reply is x, which comes from the fenced block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadCandidateIsSkippedForALaterFence()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"{{\"strategy\":\"bad\",\"orders\":\"invalid\"}}\n\n```json\n{{\"strategy\":\"x\",\"orders\":[],{Tail}}}\n```");

        Assert.Equal("x", reply?.Strategy);
    }

    /// <summary>A text that is only a list of order rows has no envelope and is not read.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that rows are only accepted inside the reply object.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reader returns null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATopLevelArrayIsNotAnEnvelope()
    {
        Assert.Null(ReplyFixture.Create().Read("[{\"unitId\":\"opponent-armor-1\",\"action\":\"explicit_move\",\"destination\":[0,0]}]"));
    }

    /// <summary>Line and block comments outside strings are removed, and the same characters inside a string are kept.</summary>
    /// <remarks>
    /// <para>Purpose: Models write comments in JSON, and the reference strips them without touching text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply is read, and its strategy keeps the // that sits inside the string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CommentsOutsideStringsAreStripped()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"strategy\":\"a // not a comment\", // note\n\"orders\":[] /* block */}");

        Assert.Equal("a // not a comment", reply?.Strategy);
    }

    /// <summary>A non-empty top-level movementOrders list makes the reader skip that object, and an empty one does not.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rejection of the old reply shape that put movement rows beside the orders list.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The object with one movement row gives an empty strategy instead of x, and the object with an empty list gives x.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOldTopLevelMovementListSkipsTheCandidate()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"movementOrders\":[{\"unitId\":\"a\"}]}")?.Strategy);
        Assert.Equal("x", fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"movementOrders\":[]}")?.Strategy);
    }

    /// <summary>An explicit_move row with no destination becomes a dropped entry that names the unit and the missing field.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reason text a commander is shown for an incomplete move.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The one order is a dropped entry with the reason that a destination hex code is required, and one actor row was counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveWithoutADestinationIsDroppedWithItsReason()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string unit = fixture.Own.Id.ToString();

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"explicit_move\",\"unitId\":{ReplyFixture.Q(unit)}}}],{Tail}}}");

        OrderEntry.Dropped dropped = Assert.IsType<OrderEntry.Dropped>(Assert.Single(reply!.Orders));
        Assert.Equal($"explicit_move {unit}: requires a destination hex code", dropped.Reason);
        Assert.Equal(1, reply.ExpandedActorRowCount);
    }

    /// <summary>In a tactical reply, assign_order and cancel_order rows are dropped with their own reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Standing orders belong to the strategic turn, so a battle beat must refuse them.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Both rows are dropped, in the order written, with the sub-unit reasons of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleDropsStandingOrders()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply? reply = fixture.Read("{\"strategy\":\"x\",\"orders\":[{\"action\":\"assign_order\",\"unitId\":\"parent:01\",\"order\":{\"type\":\"hold_fire\"}},{\"action\":\"cancel_order\",\"unitId\":\"parent:01\"}]}", tactical: true);

        Assert.Equal(
            ["assign_order parent:01: standing orders cannot be assigned to tactical sub-unit ids; use explicit_move / ranged_attack / air strikes this beat", "cancel_order parent:01: standing orders cannot be cancelled via tactical sub-unit ids this beat"],
            reply!.Orders.OfType<OrderEntry.Dropped>().Select(row => row.Reason));
    }

    /// <summary>A row with a unitIds list becomes one row for each distinct unit in the orders, ferry and missile lists.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the expansion of grouped rows, including that a repeated unit id counts once.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Each list holds two rows for the three ids, and six actor rows were counted in all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupedRowsBecomeOneRowEachInEveryList()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string ids = $"[{ReplyFixture.Q(fixture.Own.Id.ToString())},{ReplyFixture.Q(fixture.Other.Id.ToString())},{ReplyFixture.Q(fixture.Own.Id.ToString())}]";

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"explicit_move\",\"unitIds\":{ids},\"destination\":{ReplyFixture.Q(fixture.CodeB)}}}],\"ferryOrders\":[{{\"unitIds\":{ids},\"destination\":{ReplyFixture.Q(fixture.CodeB)}}}],\"missileLaunches\":[{{\"unitIds\":{ids},\"targetHexCode\":{ReplyFixture.Q(fixture.CodeB)}}}]}}");

        Assert.Equal(2, reply!.Orders.OfType<OrderEntry.ExplicitMove>().Count());
        Assert.Equal(2, reply.Ferries.Length);
        Assert.Equal(2, reply.Missiles.Length);
        Assert.Equal(6, reply.ExpandedActorRowCount);
    }

    /// <summary>A ranged_attack row is dropped when it names both targets or an unknown unit, and kept when it names one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the target rules of ranged attacks and the target resolution from a unit id.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The first row is dropped for naming two targets, the second takes the cell of the other unit, and the third is dropped as unresolved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedAttackNeedsExactlyOneTarget()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string unit = fixture.Own.Id.ToString();
        string both = $"{{\"action\":\"ranged_attack\",\"unitId\":{ReplyFixture.Q(unit)},\"targetHexCode\":{ReplyFixture.Q(fixture.CodeB)},\"targetUnitId\":{ReplyFixture.Q(fixture.Other.Id.ToString())}}}";
        string byUnit = $"{{\"action\":\"ranged_attack\",\"unitId\":{ReplyFixture.Q(unit)},\"targetUnitId\":{ReplyFixture.Q(fixture.Other.Id.ToString())}}}";
        string unknown = $"{{\"action\":\"ranged_attack\",\"unitId\":{ReplyFixture.Q(unit)},\"targetUnitId\":\"zz-i9\"}}";

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{both},{byUnit},{unknown}]}}");

        Assert.Equal($"ranged_attack {unit}: requires exactly one of targetHexCode or targetUnitId", ((OrderEntry.Dropped)reply!.Orders[0]).Reason);
        Assert.Equal(fixture.Other.Cell, ((OrderEntry.RangedAttack)reply.Orders[1]).Target);
        Assert.Equal($"ranged_attack {unit}: target zz-i9 could not be resolved", ((OrderEntry.Dropped)reply.Orders[2]).Reason);
    }

    /// <summary>A row with an unknown action, no action or no unit is dropped with a reason that names what was wrong.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the wording of the reasons for malformed rows.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reasons name the action fly, the missing action as undefined and the missing unit id, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownActionNamesItself()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string unit = fixture.Own.Id.ToString();

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"fly\",\"unitId\":{ReplyFixture.Q(unit)}}},{{\"unitId\":{ReplyFixture.Q(unit)}}},{{\"action\":\"move\"}}]}}");

        Assert.Equal(
            [$"{unit}: unknown action fly", $"{unit}: unknown action undefined", "move entry dropped: requires unitId or unitIds"],
            reply!.Orders.OfType<OrderEntry.Dropped>().Select(row => row.Reason));
    }

    /// <summary>Callback subscriptions are read from text and object forms, and an infrastructure one keeps the hex cell instead of the briefing code.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the normal form of callbacks that the host stores for later turns.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Five callbacks survive and turns(0) and the unknown event are left out. The two infrastructure ones hold the cell index of their codes, the first also with the target type urban, and the turns callback holds a count of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInfrastructureCallbackStoresTheCellNotTheCode()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"callbacks\":[\"infrastructure_destroyed(urban,{fixture.CodeA})\",{{\"event\":\"infrastructure_destroyed\",\"params\":{{\"hex\":{ReplyFixture.Q(fixture.CodeB)}}}}},\"turns: 2.7\",\"turns(0)\",\"unit_destroyed(a2)\",\"unknown(1)\",{{\"event\":\"unit_arrived(x)\"}}]}}");

        Assert.Equal(
            ["infrastructure_destroyed", "infrastructure_destroyed", "turns", "unit_destroyed", "unit_arrived"],
            reply!.Callbacks.Select(callback => callback.Event));
        Assert.Equal(fixture.Own.Cell.ToString(), reply.Callbacks[0].Params["h3Index"]!.GetValue<string>());
        Assert.Equal("urban", reply.Callbacks[0].Params["targetType"]!.GetValue<string>());
        Assert.Equal(fixture.Other.Cell.ToString(), reply.Callbacks[1].Params["h3Index"]!.GetValue<string>());
        Assert.Equal(2, reply.Callbacks[2].Params["n"]!.GetValue<double>());
    }

    /// <summary>A compact subscription is read as JavaScript's patterns and numbers read it.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript accepts a hexadecimal count, and its dot stops at a carriage return and at the line and paragraph separators, where .NET's goes on.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Only the hexadecimal count survives, as 16. The texts with a line terminator in the argument are skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACompactCallbackIsReadAsJavaScriptReadsIt()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply? reply = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"callbacks\":[\"turns(0x10)\",\"unit_destroyed(a\\r2)\",\"unit_destroyed(a\\u20282)\",\"unit_destroyed: a\\u20292\"]}");

        ParsedCallback callback = Assert.Single(reply!.Callbacks);
        Assert.Equal("turns", callback.Event);
        Assert.Equal(16, callback.Params["n"]!.GetValue<double>());
    }

    /// <summary>Memory update rows are kept only when they have a key and a write with content or a delete.</summary>
    /// <remarks>
    /// <para>Purpose: Guards which rows become writes and deletes and how an unknown tier is read.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Four updates are kept: two writes with content, one delete, and one write with empty content whose unknown tier is read as no tier. The rows without a key or without an action or content are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MemoryUpdatesNeedAKeyAndAnActionOrContent()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"memoryUpdates\":[{\"key\":\"a\",\"content\":\"c\",\"tier\":\"stored\"},{\"key\":\"b\",\"value\":\"v\"},{\"key\":\"c\"},{\"action\":\"delete\",\"key\":\"d\"},{\"action\":\"write\"},{\"key\":\"e\",\"action\":\"write\",\"tier\":\"x\"}]}");

        Assert.Equal(
            [new MemoryUpdate(true, "a", "c", "stored"), new MemoryUpdate(true, "b", "v", null), new MemoryUpdate(false, "d", string.Empty, null), new MemoryUpdate(true, "e", string.Empty, null)],
            reply!.MemoryUpdates);
    }

    /// <summary>A campaign target is kept when it is a hex code, trimmed, and dropped with a reason when it is a place name.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the single field that a campaign target may hold.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The padded code is read as the code, Paris gives no target and one drop reason, and a reply without the field has no drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACampaignTargetKeepsACodeAndDropsAnythingElse()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        Assert.Equal(fixture.CodeA, fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"campaignTarget\":\" {fixture.CodeA} \"}}")!.CampaignTarget);
        ParsedReply dropped = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"campaignTarget\":\"Paris\"}")!;
        Assert.Null(dropped.CampaignTarget);
        Assert.Contains("campaignTarget dropped: expected one two-character hex code.", dropped.OtherDrops);
        Assert.Empty(fixture.Read("{\"strategy\":\"x\",\"orders\":[]}")!.OtherDrops);
    }

    /// <summary>A tactical reply ignores operations and posture, and refuses a campaign target.</summary>
    /// <remarks>
    /// <para>Purpose: Those fields belong to the strategic turn only.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The strategic reading keeps one operation and the Blitz posture. The tactical reading has none of them and no target, and gives one drop reason for the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATacticalReplyReadsNoOperationsPostureOrTarget()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string body = $"{{\"strategy\":\"x\",\"orders\":[],\"operations\":[{{\"action\":\"cancel\",\"id\":\"op-1\"}}],\"posture\":\"blitz\",\"campaignTarget\":{ReplyFixture.Q(fixture.CodeA)}}}";

        ParsedReply strategic = fixture.Read(body)!;
        ParsedReply tactical = fixture.Read(body, tactical: true)!;

        Assert.Single(strategic.Operations);
        Assert.Equal(Posture.Blitz, strategic.Posture);
        Assert.Empty(tactical.Operations);
        Assert.Null(tactical.Posture);
        Assert.Null(tactical.CampaignTarget);
        Assert.Equal("campaignTarget dropped: expected one two-character hex code.", Assert.Single(tactical.OtherDrops));
    }

    /// <summary>A posture that is not one of the known names is dropped with a reason that lists the valid names.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the wording of the posture reason so a model can correct itself.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply has no posture and one drop reason that lists every posture name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownPostureIsDroppedWithTheList()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"posture\":\"wild\"}")!;

        Assert.Null(reply.Posture);
        Assert.Equal($"posture dropped: expected one of {string.Join(", ", Enum.GetValues<Posture>().Select(Postures.Name))}.", Assert.Single(reply.OtherDrops));
    }

    /// <summary>A reply that has a bad value in many fields gives its drop reasons in the order of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Reasons are shown to the model as a list, and the order is part of what is compared in parity checks.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The production reason is separate, and the other reasons run from air strikes through ferries, air drops, missiles, operations, target and posture to the held fire list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DropReasonsKeepTheReferencesOrder()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply reply = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[],\"airStrikes\":[[]],\"ferryOrders\":[[]],\"airDrops\":[[]],\"missileLaunches\":[[]],\"operations\":\"x\",\"campaignTarget\":\"no\",\"posture\":\"no\",\"holdAutomaticFireAgainst\":\"a2\"}")!;

        Assert.Equal("productionOrders dropped: production tool group is disabled.", Assert.Single(reply.ProductionDrops));
        Assert.Equal(
            ["airStrikes entry dropped: requires unitId, targetType, and exactly one of targetHexCode or targetUnitId.", "ferryOrders entry dropped: requires unitId and valid destination hex code.", "airDrops entry dropped: requires unitId and valid destination hex code.", "missileLaunches entry dropped: requires unitId and a valid targetHexCode.", "operations dropped: expected an array."],
            reply.OtherDrops.Take(5));
        Assert.StartsWith("campaignTarget dropped", reply.OtherDrops[5], StringComparison.Ordinal);
        Assert.StartsWith("posture dropped", reply.OtherDrops[6], StringComparison.Ordinal);
        Assert.Equal("holdAutomaticFireAgainst dropped: expected a list of side codes.", reply.OtherDrops[7]);
    }

    /// <summary>In a tactical reply, missile launches are dropped with one reason, and only when the model wrote rows.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles cannot launch during a battle, but an empty list is not an error.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The reply with a row has one battle reason and no launches, and the reply with an empty list has no reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileLaunchInABattleIsOneReasonOnlyWhenRowsWereGiven()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply with = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"missileLaunches\":[{{\"unitId\":{ReplyFixture.Q(fixture.Own.Id.ToString())},\"targetHexCode\":{ReplyFixture.Q(fixture.CodeB)}}}]}}", tactical: true)!;
        ParsedReply without = fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"missileLaunches\":[]}", tactical: true)!;

        Assert.Equal("missileLaunches dropped: missiles cannot launch during a battle.", Assert.Single(with.OtherDrops));
        Assert.Empty(with.Missiles);
        Assert.Empty(without.OtherDrops);
    }

    /// <summary>Air strike rows are kept when they name a unit, a target type and exactly one target, and dropped otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the checks of air strike rows, including the case and spaces of the target type.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Two strikes are kept, the first with the Urban type read from padded capitals, and two rows are dropped with reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirStrikeNeedsAUnitATypeAndOneTarget()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string unit = ReplyFixture.Q(fixture.Own.Id.ToString());

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"airStrikes\":[{{\"unitId\":{unit},\"targetType\":\" URBAN \",\"targetHexCode\":{ReplyFixture.Q(fixture.CodeB)}}},{{\"unitId\":{unit},\"targetType\":\"units\",\"targetUnitId\":{ReplyFixture.Q(fixture.Other.Id.ToString())}}},{{\"unitId\":{unit},\"targetType\":\"ships\",\"targetHexCode\":{ReplyFixture.Q(fixture.CodeB)}}},{{\"unitId\":{unit},\"targetType\":\"units\"}}]}}")!;

        Assert.Equal(2, reply.AirStrikes.Length);
        Assert.Equal(AgentWars.Core.Orders.StrikeTarget.Urban, reply.AirStrikes[0].TargetType);
        Assert.Equal(2, reply.OtherDrops.Length);
    }

    /// <summary>With the production group on, each kind of production row is kept or dropped with the numbered reason of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Guards every refusal of a production row in one reply, and the refusal of a field that is not a list.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Three rows are kept, seven reasons name their row numbers in order, and a production field that is an object gives one reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProductionRowsAreReadWhenTheGroupIsOn()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string hex = ReplyFixture.Q(fixture.CodeA);

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":[{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"armor\",\"count\":3}},{{\"action\":\"set_build_queue\",\"hex\":{hex},\"unitType\":\"fortification\",\"count\":100}},{{\"action\":\"raise_mercenaries\",\"hex\":{hex},\"unitType\":\"missile\",\"count\":1}},{{\"action\":\"raise_mercenaries\",\"hex\":{hex},\"unitType\":\"air\",\"count\":2}},{{\"action\":\"rehire_mercenary\"}},{{\"action\":\"dismiss_mercenary\",\"unitId\":\" a1-m1 \"}},{{\"action\":\"x\"}},5,{{\"action\":\"set_build_queue\",\"hex\":\"@@\"}},{{\"action\":\"set_build_queue\",\"hex\":{ReplyFixture.Q(fixture.UnusedCode())},\"unitType\":\"armor\",\"count\":1}}]}}", production: true)!;

        Assert.Equal(3, reply.Production.Length);
        Assert.Equal(
            [
                "productionOrders[1]: set_build_queue count must be an integer from 1 to 99.",
                "productionOrders[2]: raise_mercenaries requires unitType.",
                "productionOrders[4]: rehire_mercenary requires unitId.",
                "productionOrders[6]: unknown action.",
                "productionOrders[7]: entry must be an object.",
                "productionOrders[8]: hex must be a 2-character briefing code.",
                "productionOrders[9]: unknown hex code for active context.",
            ],
            reply.ProductionDrops);
        Assert.Equal("productionOrders must be an array when present.", Assert.Single(fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"productionOrders\":{}}", production: true)!.ProductionDrops));
    }

    /// <summary>The propaganda text loses invisible characters and extra spaces, and is capped.</summary>
    /// <remarks>
    /// <para>Purpose: Broadcasts are shown to other seats, so the reader cleans them as the reference does.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Spaces and the zero-width character are folded into single spaces and trimmed, a missing or non-text broadcast is empty, and a long one is cut to 280 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABroadcastIsCleanedAndTrimmed()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        Assert.Equal("We stand firm.", fixture.Read("{\"strategy\":\"s\",\"propaganda\":\"  We\\u200B   stand\\tfirm.  \",\"orders\":[]}")!.Propaganda);
        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"hold\",\"orders\":[],\"callbacks\":[]}")!.Propaganda);
        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"s\",\"propaganda\":42,\"orders\":[]}")!.Propaganda);
        Assert.Equal(280, fixture.Read($"{{\"strategy\":\"s\",\"propaganda\":\"{new string('x', 400)}\",\"orders\":[]}}")!.Propaganda.Length);
    }

    /// <summary>Cancel, embark and disembark rows stay in the order they were written, with the bad one dropped in place.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the reader keeps the order of rows, which the host applies in turn.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The rows read as a cancel, an embark with the trimmed ship id, a dropped embark and a disembark with its destination cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGroupedReplyStaysInTheOrderTheModelWroteIt()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string own = ReplyFixture.Q(fixture.Own.Id.ToString());

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[{{\"action\":\"cancel_order\",\"unitId\":{own}}},{{\"action\":\"embark\",\"unitId\":{own},\"navalUnitId\":\" n1 \"}},{{\"action\":\"embark\",\"unitId\":{own}}},{{\"action\":\"disembark\",\"unitId\":{own},\"destination\":{ReplyFixture.Q(fixture.CodeB)}}}]}}")!;

        Assert.IsType<OrderEntry.CancelOrder>(reply.Orders[0]);
        Assert.Equal("n1", ((OrderEntry.Embark)reply.Orders[1]).Ship);
        Assert.StartsWith("embark", ((OrderEntry.Dropped)reply.Orders[2]).Reason, StringComparison.Ordinal);
        Assert.Equal(fixture.Other.Cell, ((OrderEntry.Disembark)reply.Orders[3]).Destination);
    }

    /// <summary>Checks a reply that names a key twice.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript keeps the last value, and a JSON object of .NET throws when such a text is read.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The last value counts, at the top and inside a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedKeyKeepsItsLastValue()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply? reply = fixture.Read($"{{\"strategy\":\"first\",\"strategy\":\"second\",\"orders\":[{{\"unitId\":\"x\",\"unitId\":\"{fixture.Own.Id}\",\"action\":\"cancel_order\"}}],{Tail}}}");

        Assert.Equal("second", reply?.Strategy);
        Assert.Equal(new OrderEntry.CancelOrder(fixture.Own.Id.ToString()), Assert.Single(reply!.Orders));
    }

    /// <summary>Checks a reply with half of a two-part character escape.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript reads the half, and .NET throws when such a text is read.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reply is read, with the replacement character in its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHalfCharacterEscapeDoesNotLoseTheReply()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"{{\"strategy\":\"hold \\ud83d\",\"orders\":[],{Tail}}}");

        Assert.Equal("hold \ufffd", reply?.Strategy);
    }
}
