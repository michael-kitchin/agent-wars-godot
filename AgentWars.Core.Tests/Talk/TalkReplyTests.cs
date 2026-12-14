using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.Talk;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests the reading of a talk reply and its schema.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's tests of the talk reply, the agreement entries and the reply schema, and adds the cases for a whole number written with a point and for white space.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes. The reference names the rule for each dropped agreement entry, and the port only counts them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkReplyTests
{
    /// <summary>The seat that talks.</summary>
    private static readonly SeatId Own = new(2);

    /// <summary>The first other side.</summary>
    private static readonly SeatId Second = new(3);

    /// <summary>The second other side.</summary>
    private static readonly SeatId Third = new(4);

    /// <summary>The sides the seat may write to.</summary>
    private static readonly ImmutableArray<(SeatId Seat, string Code)> Sides = [(Second, "a2"), (Third, "a3")];

    /// <summary>Reads a reply for the seat, with agreements allowed unless said otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: The cases share the seats.</para>
    /// <para>When to use: In every case.</para>
    /// <para>Expected outcome: The parsed reply, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The model's text.</param>
    /// <param name="agreements">Whether agreements are allowed.</param>
    private static ParsedTalkReply? Parse(string text, bool agreements = true) => TalkReplyParser.Parse(text, Own, Sides, agreements);

    /// <summary>Builds the JSON of a valid new agreement entry with some fields changed.</summary>
    /// <remarks>
    /// <para>Purpose: Each case changes only the field it breaks.</para>
    /// <para>When to use: In the agreement cases.</para>
    /// <para>Expected outcome: The entry as an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="changes">The fields to set, each as a name and a JSON value.</param>
    private static JsonObject Entry(params (string Name, string Json)[] changes)
    {
        JsonObject entry = (JsonObject)JsonNode.Parse("{\"id\":0,\"with\":\"a2\",\"kind\":\"non_aggression\",\"terms\":\"No strikes.\",\"zone\":[],\"against\":\"none\",\"endTurn\":8,\"status\":\"active\",\"intent\":\"keep\",\"reason\":\"Quiet.\"}")!;
        foreach ((string name, string json) in changes)
        {
            entry[name] = JsonNode.Parse(json);
        }

        return entry;
    }

    /// <summary>Wraps agreement entries in a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case read a list of entries through the whole parser.</para>
    /// <para>When to use: In the agreement cases.</para>
    /// <para>Expected outcome: The text of a reply with those agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The entries.</param>
    private static string Reply(params JsonNode?[] entries) => $"{{\"messages\":[],\"stances\":[],\"agreements\":{new JsonArray(entries).ToJsonString()}}}";

    /// <summary>A clean and a fenced reply both become seats.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The same messages and stances from either text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACleanAndAFencedReplyBecomeSeats()
    {
        const string Json = "{\"messages\":[{\"to\":\"a2\",\"text\":\"Peace.\"}],\"stances\":[{\"toward\":\"a3\",\"stance\":\"wary\",\"reason\":\"Watching.\",\"trust\":1,\"threat\":2}]}";

        ParsedTalkReply clean = Parse(Json)!;
        ParsedTalkReply fenced = Parse($"Here is my answer.\n```json\n{Json}\n```\nDone.")!;

        Assert.Equal([new TalkMessage(Second, "Peace.")], clean.Messages);
        Assert.Equal([new TalkStance(Third, Stance.Wary, "Watching.", 1, 2)], clean.Stances);
        Assert.Equal(clean.Messages, fenced.Messages);
        Assert.Equal(clean.Stances, fenced.Stances);
        Assert.Equal(0, clean.DroppedCount);
    }

    /// <summary>Codes are trimmed and cased, and bad entries are counted.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A padded upper case code is accepted, and an unknown code, the own side, an empty text, a repeated side and a bad stance each add one to the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CodesAreTrimmedAndCasedAndBadEntriesAreCounted()
    {
        ParsedTalkReply reply = Parse("{\"messages\":[{\"to\":\" A2 \",\"text\":\"Hello.\"},{\"to\":\"a9\",\"text\":\"Lost.\"},{\"to\":\"a1\",\"text\":\"Self.\"},{\"to\":\"a3\",\"text\":\"   \"},{\"to\":\"a2\",\"text\":\"Again.\"},7],\"stances\":[{\"toward\":\"a3\",\"stance\":\"jealous\"},{\"toward\":\"a3\",\"stance\":\"cordial\"},{\"toward\":\"a3\",\"stance\":\"wary\"}]}")!;

        Assert.Equal([new TalkMessage(Second, "Hello.")], reply.Messages);
        Assert.Equal([new TalkStance(Third, Stance.Cordial, string.Empty, null, null)], reply.Stances);
        Assert.Equal(7, reply.DroppedCount);
    }

    /// <summary>Long text is cut, and text that is not an object gives no reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A message of 400 characters keeps 280. No braces, a closing brace first, invalid JSON and a list inside braces give null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LongTextIsCutAndTextThatIsNotAnObjectGivesNoReply()
    {
        ParsedTalkReply reply = Parse($"{{\"messages\":[{{\"to\":\"a2\",\"text\":\"{new string('x', 400)}\"}}],\"stances\":[]}}")!;

        Assert.Equal(280, reply.Messages[0].Text.Length);
        Assert.Null(Parse("I have nothing to say."));
        Assert.Null(Parse("} {"));
        Assert.Null(Parse("I have nothing to say { today."));
        Assert.Null(Parse("{ [1, 2] }"));
    }

    /// <summary>Trust and threat are kept when valid and null when missing or out of range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case of the reference, and adds a whole number written with a point and one written as text.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 0 to 4 stay, including 3.0 and "2", and 5, -1, 2.5 and a missing score are null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScoresAreKeptWhenValidAndNullOtherwise()
    {
        ParsedTalkReply reply = Parse("{\"stances\":[{\"toward\":\"a2\",\"stance\":\"wary\",\"trust\":3.0,\"threat\":\"2\"},{\"toward\":\"a3\",\"stance\":\"wary\",\"trust\":5,\"threat\":-1}]}")!;
        ParsedTalkReply odd = Parse("{\"stances\":[{\"toward\":\"a2\",\"stance\":\"wary\",\"trust\":2.5}]}")!;

        Assert.Equal((3, 2), (reply.Stances[0].Trust, reply.Stances[0].Threat));
        Assert.Equal((null, null), (reply.Stances[1].Trust, reply.Stances[1].Threat));
        Assert.Null(odd.Stances[0].Trust);
        Assert.Null(odd.Stances[0].Threat);
    }

    /// <summary>White space of JavaScript around a code or a reply does no harm.</summary>
    /// <remarks>
    /// <para>Purpose: A reply may carry a no-break space or a line separator, which JavaScript trims.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The code is read, and the reply is read from the braces out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void JavaScriptWhiteSpaceAroundACodeOrAReplyDoesNoHarm()
    {
        ParsedTalkReply reply = Parse("\u00a0\u2028 {\"messages\":[{\"to\":\"\u00a0a3\u2003\",\"text\":\"Hello.\"}]} \ufeff")!;

        Assert.Equal([new TalkMessage(Third, "Hello.")], reply.Messages);
    }

    /// <summary>An agreements key is read only when agreements are allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With agreements allowed one is read. Otherwise none is read and none is counted as dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementsKeyIsReadOnlyWhenAgreementsAreAllowed()
    {
        string text = Reply(Entry(), Entry(("kind", "\"alliance\"")));

        ParsedTalkReply allowed = Parse(text)!;
        ParsedTalkReply refused = Parse(text, false)!;

        Assert.Single(allowed.Agreements);
        Assert.Equal(1, allowed.DroppedCount);
        Assert.Empty(refused.Agreements);
        Assert.Equal(0, refused.DroppedCount);
    }

    /// <summary>A valid new entry is kept with number 0.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first agreement case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The entry is kept with number 0 and the side a2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AValidNewEntryIsKeptWithNumberZero()
    {
        ParsedTalkReply reply = Parse(Reply(Entry()))!;

        Assert.Equal(0, reply.DroppedCount);
        Assert.Equal((0, Second), (reply.Agreements[0].Id, reply.Agreements[0].With));
    }

    /// <summary>Each failed rule drops its entry and counts it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second agreement case of the reference. The port counts the drops and does not name the rule.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Twelve bad entries are dropped and the valid one stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachFailedRuleDropsItsEntryAndCountsIt()
    {
        JsonNode?[] bad =
        [
            JsonValue.Create("not an object"),
            Entry(("id", "-1")),
            Entry(("with", "\"a9\"")),
            Entry(("with", "\"a1\"")),
            Entry(("kind", "\"alliance\"")),
            Entry(("status", "\"agreed\"")),
            Entry(("intent", "\"maybe\"")),
            Entry(("terms", "\"   \"")),
            Entry(("endTurn", "8.5")),
            Entry(("endTurn", "1e999")),
            Entry(("id", "1e21")),
            Entry(("kind", "\"joint_action\""), ("against", "\"a2\"")),
            Entry(("kind", "\"no_entry_zone\""), ("zone", "[\" \", 4]")),
        ];

        ParsedTalkReply reply = Parse(Reply([.. bad, Entry()]))!;

        Assert.Single(reply.Agreements);
        Assert.Equal(bad.Length, reply.DroppedCount);
    }

    /// <summary>An entry with or against the own seat is dropped even when the own seat is addressable.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third agreement case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both entries are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEntryWithOrAgainstTheOwnSeatIsDropped()
    {
        ImmutableArray<(SeatId Seat, string Code)> all = [(Own, "a1"), .. Sides];

        ParsedTalkReply reply = TalkReplyParser.Parse(Reply(Entry(("with", "\"a1\"")), Entry(("kind", "\"joint_action\""), ("against", "\"a1\""))), Own, all, true)!;

        Assert.Empty(reply.Agreements);
        Assert.Equal(2, reply.DroppedCount);
    }

    /// <summary>A repeated positive number is dropped, and a repeated zero is not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth agreement case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One drop for the repeated 5 and none for the two new entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedPositiveNumberIsDroppedAndARepeatedZeroIsNot()
    {
        Assert.Equal(1, Parse(Reply(Entry(("id", "5")), Entry(("id", "5"), ("terms", "\"Again.\""))))!.DroppedCount);
        Assert.Equal(0, Parse(Reply(Entry(), Entry(("terms", "\"Second.\""))))!.DroppedCount);
        Assert.Equal(0, Parse(Reply(Entry(("id", "5.0"))))!.DroppedCount);
    }

    /// <summary>The zone and the third side apply only to their own kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth agreement case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A plain pact drops the zone and the third side. A joint action keeps the third side and a zone keeps its trimmed codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ZoneAndAgainstApplyOnlyToTheirOwnKinds()
    {
        OfferedAgreement plain = Parse(Reply(Entry(("zone", "[\"D4\"]"), ("against", "\"a3\""))))!.Agreements[0];
        OfferedAgreement joint = Parse(Reply(Entry(("kind", "\"joint_action\""), ("against", "\"a3\""))))!.Agreements[0];
        OfferedAgreement zone = Parse(Reply(Entry(("kind", "\"no_entry_zone\""), ("zone", "[\" D4 \", \"DO\"]"))))!.Agreements[0];

        Assert.Empty(plain.ZoneCodes);
        Assert.Null(plain.Against);
        Assert.Equal(Third, joint.Against);
        Assert.Equal(["D4", "DO"], zone.ZoneCodes);
    }

    /// <summary>A value that is not a list gives no agreements and no drops.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last agreement case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No agreements and no drops for an object and for a missing field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANonListGivesNoAgreementsAndNoDrops()
    {
        ParsedTalkReply listed = Parse("{\"agreements\":{\"id\":0}}")!;
        ParsedTalkReply missing = Parse("{\"messages\":[]}")!;

        Assert.Empty(listed.Agreements);
        Assert.Equal(0, listed.DroppedCount);
        Assert.Equal(0, missing.DroppedCount);
    }

    /// <summary>The response format offers the side codes in both enums and limits the scores.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the schema cases of the reference: the codes, the required scores from 0 to 4, and the agreements that are absent by default and list ten required properties when included.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The enums and required lists of the schema.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheResponseFormatOffersTheCodesAndLimitsTheScores()
    {
        JsonObject plain = TalkReplySchema.ResponseFormat(["a2", "a3"], false, AgreementNames.Kinds);
        JsonObject full = TalkReplySchema.ResponseFormat(["a2", "a3"], true, AgreementNames.Kinds);

        JsonNode schema = plain["json_schema"]!["schema"]!;
        JsonNode stance = schema["properties"]!["stances"]!["items"]!;
        Assert.Equal("[\"a2\",\"a3\"]", schema["properties"]!["messages"]!["items"]!["properties"]!["to"]!["enum"]!.ToJsonString());
        Assert.Equal("[\"a2\",\"a3\"]", stance["properties"]!["toward"]!["enum"]!.ToJsonString());
        Assert.Equal("[0,1,2,3,4]", stance["properties"]!["trust"]!["enum"]!.ToJsonString());
        Assert.Equal("[\"toward\",\"stance\",\"trust\",\"threat\",\"reason\"]", stance["required"]!.ToJsonString());
        Assert.Null(schema["properties"]!["agreements"]);
        Assert.Equal("[\"messages\",\"stances\"]", schema["required"]!.ToJsonString());
        JsonNode agreement = full["json_schema"]!["schema"]!["properties"]!["agreements"]!["items"]!;
        Assert.Equal(10, agreement["required"]!.AsArray().Count);
        Assert.Equal("[\"a2\",\"a3\",\"none\"]", agreement["properties"]!["against"]!["enum"]!.ToJsonString());
    }
}
