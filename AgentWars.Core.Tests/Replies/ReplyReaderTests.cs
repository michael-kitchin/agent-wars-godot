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
    private const string Tail = "\"airStrikes\":[],\"ferryOrders\":[],\"callbacks\":[]";

    [Fact]
    public void ANullStrategyAndOmittedOrdersAreAccepted()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"{{\"strategy\":null,\"orders\":[],{Tail}}}");

        Assert.NotNull(reply);
        Assert.Equal(string.Empty, reply.Strategy);
        Assert.Empty(reply.Orders);
    }

    [Fact]
    public void ABraceInProseAfterTheObjectDoesNotBreakIt()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"Here you go:\n{{\"strategy\":\"hold\",\"orders\":[],{Tail}}}\nNote: brace }} may appear in prose after the object.");

        Assert.Equal("hold", reply?.Strategy);
    }

    [Fact]
    public void ABadCandidateIsSkippedForALaterFence()
    {
        ParsedReply? reply = ReplyFixture.Create().Read($"{{\"strategy\":\"bad\",\"orders\":\"invalid\"}}\n\n```json\n{{\"strategy\":\"x\",\"orders\":[],{Tail}}}\n```");

        Assert.Equal("x", reply?.Strategy);
    }

    [Fact]
    public void ATopLevelArrayIsNotAnEnvelope()
    {
        Assert.Null(ReplyFixture.Create().Read("[{\"unitId\":\"opponent-armor-1\",\"action\":\"explicit_move\",\"destination\":[0,0]}]"));
    }

    [Fact]
    public void CommentsOutsideStringsAreStripped()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"strategy\":\"a // not a comment\", // note\n\"orders\":[] /* block */}");

        Assert.Equal("a // not a comment", reply?.Strategy);
    }

    [Fact]
    public void AnOldTopLevelMovementListSkipsTheCandidate()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"movementOrders\":[{\"unitId\":\"a\"}]}")?.Strategy);
        Assert.Equal("x", fixture.Read("{\"strategy\":\"x\",\"orders\":[],\"movementOrders\":[]}")?.Strategy);
    }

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

    [Fact]
    public void ABattleDropsStandingOrders()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        ParsedReply? reply = fixture.Read("{\"strategy\":\"x\",\"orders\":[{\"action\":\"assign_order\",\"unitId\":\"parent:01\",\"order\":{\"type\":\"hold_fire\"}},{\"action\":\"cancel_order\",\"unitId\":\"parent:01\"}]}", tactical: true);

        Assert.Equal(
            ["assign_order parent:01: standing orders cannot be assigned to tactical sub-unit ids; use explicit_move / ranged_attack / air strikes this beat", "cancel_order parent:01: standing orders cannot be cancelled via tactical sub-unit ids this beat"],
            reply!.Orders.OfType<OrderEntry.Dropped>().Select(row => row.Reason));
    }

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

    [Fact]
    public void MemoryUpdatesNeedAKeyAndAnActionOrContent()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"memoryUpdates\":[{\"key\":\"a\",\"content\":\"c\",\"tier\":\"stored\"},{\"key\":\"b\",\"value\":\"v\"},{\"key\":\"c\"},{\"action\":\"delete\",\"key\":\"d\"},{\"action\":\"write\"},{\"key\":\"e\",\"action\":\"write\",\"tier\":\"x\"}]}");

        Assert.Equal(
            [new MemoryUpdate(true, "a", "c", "stored"), new MemoryUpdate(true, "b", "v", null), new MemoryUpdate(false, "d", string.Empty, null), new MemoryUpdate(true, "e", string.Empty, null)],
            reply!.MemoryUpdates);
    }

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

    [Fact]
    public void AnUnknownPostureIsDroppedWithTheList()
    {
        ParsedReply reply = ReplyFixture.Create().Read("{\"strategy\":\"x\",\"orders\":[],\"posture\":\"wild\"}")!;

        Assert.Null(reply.Posture);
        Assert.Equal($"posture dropped: expected one of {string.Join(", ", Enum.GetValues<Posture>().Select(Postures.Name))}.", Assert.Single(reply.OtherDrops));
    }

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

    [Fact]
    public void ABroadcastIsCleanedAndTrimmed()
    {
        ReplyFixture fixture = ReplyFixture.Create();

        Assert.Equal("We stand firm.", fixture.Read("{\"strategy\":\"s\",\"propaganda\":\"  We\\u200B   stand\\tfirm.  \",\"orders\":[]}")!.Propaganda);
        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"hold\",\"orders\":[],\"callbacks\":[]}")!.Propaganda);
        Assert.Equal(string.Empty, fixture.Read("{\"strategy\":\"s\",\"propaganda\":42,\"orders\":[]}")!.Propaganda);
        Assert.Equal(280, fixture.Read($"{{\"strategy\":\"s\",\"propaganda\":\"{new string('x', 400)}\",\"orders\":[]}}")!.Propaganda.Length);
    }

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
}
