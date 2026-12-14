using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Replies;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Runs replies with a wrong JSON type in every field through the whole reply pipeline.</summary>
/// <remarks>
/// <para>Purpose: A model's reply is untrusted text. Nothing it holds may throw out of the reader or out of the steps that apply it.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every reply is read and applied, or is not an envelope. No exception comes out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyHostileInputTests
{
    /// <summary>JSON texts of the wrong type, or of an odd size or content, that the test puts in every field.</summary>
    /// <remarks>
    /// <para>Purpose: A model may put anything in a field. The list holds null, numbers that are negative, fractional or too large, booleans, empty and odd strings, lone surrogates, lists, nested lists and objects.</para>
    /// <para>When to use: By Replies, once for each field and each key of each row.</para>
    /// <para>Expected outcome: The raw JSON text of each value, ready to be placed in a reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] BadValues =
    [
        "null", "0", "-1", "1.5", "1e999", "-1e999", "123456789012345678901234567890", "true", "false", "\"\"", "\" \"", "\"NaN\"", "\"Infinity\"", "\"5\"", "\"ZZ\"", "\"a2\"", "\"\\u0000\"", "\"\\ud83d\"",
        "[]", "[[]]", "[null]", "[[1,2]]", "[\"\"]", "[0]", "{}", "{\"a\":1}", "[{}]",
    ];

    /// <summary>Builds a row for each kind of list, with fields that are right.</summary>
    /// <remarks>
    /// <para>Purpose: Each key of such a row is then replaced with every bad value in turn.</para>
    /// <para>When to use: By the test of wrong types.</para>
    /// <para>Expected outcome: One field name, and the row's text, for each kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The match.</param>
    private static (string Field, string Row)[] Rows(ReplyFixture fixture)
    {
        string own = ReplyFixture.Q(fixture.Own.Id.ToString());
        string other = ReplyFixture.Q(fixture.Other.Id.ToString());
        string a = ReplyFixture.Q(fixture.CodeA);
        string b = ReplyFixture.Q(fixture.CodeB);
        return
        [
            ("orders", $"{{\"action\":\"assign_order\",\"unitId\":{own},\"order\":{{\"type\":\"march\",\"destination\":{b},\"avoidEnemies\":true,\"maxDistance\":3,\"engageEnRoute\":true}}}}"),
            ("orders", $"{{\"action\":\"assign_order\",\"unitId\":{own},\"order\":{{\"type\":\"defend\",\"defendHex\":{b}}}}}"),
            ("orders", $"{{\"action\":\"assign_order\",\"unitId\":{own},\"order\":{{\"type\":\"patrol\",\"waypoints\":[{a},{b}]}}}}"),
            ("orders", $"{{\"action\":\"assign_order\",\"unitId\":{own},\"order\":{{\"type\":\"pursue\",\"targetUnitId\":{other}}}}}"),
            ("orders", $"{{\"action\":\"cancel_order\",\"unitId\":{own}}}"),
            ("orders", $"{{\"action\":\"explicit_move\",\"unitId\":{own},\"destination\":{b}}}"),
            ("orders", $"{{\"action\":\"ranged_attack\",\"unitId\":{own},\"targetHexCode\":{b}}}"),
            ("orders", $"{{\"action\":\"ranged_attack\",\"unitId\":{own},\"targetUnitId\":{other}}}"),
            ("orders", $"{{\"action\":\"transport_move\",\"unitId\":{own},\"navalUnitId\":{other},\"destination\":{b}}}"),
            ("orders", $"{{\"action\":\"disembark\",\"unitId\":{own},\"destination\":{b}}}"),
            ("orders", $"{{\"action\":\"embark\",\"unitId\":{own},\"navalUnitId\":{other}}}"),
            ("orders", $"{{\"action\":\"explicit_move\",\"unitIds\":[{own},{other}],\"destination\":{b}}}"),
            ("airStrikes", $"{{\"unitId\":{own},\"targetType\":\"units\",\"targetHexCode\":{b}}}"),
            ("airStrikes", $"{{\"unitId\":{own},\"targetType\":\"urban\",\"targetUnitId\":{other}}}"),
            ("ferryOrders", $"{{\"unitId\":{own},\"destination\":{b}}}"),
            ("airDrops", $"{{\"unitId\":{own},\"destination\":{b}}}"),
            ("missileLaunches", $"{{\"unitId\":{own},\"targetHexCode\":{b}}}"),
            ("productionOrders", $"{{\"action\":\"set_build_queue\",\"hex\":{a},\"unitType\":\"infantry\",\"count\":2}}"),
            ("productionOrders", $"{{\"action\":\"raise_mercenaries\",\"hex\":{a},\"unitType\":\"infantry\",\"count\":2}}"),
            ("productionOrders", $"{{\"action\":\"rehire_mercenary\",\"unitId\":{own}}}"),
            ("productionOrders", $"{{\"action\":\"dismiss_mercenary\",\"unitId\":{own}}}"),
            ("callbacks", $"{{\"event\":\"infrastructure_destroyed\",\"params\":{{\"hex\":{b},\"targetType\":\"urban\"}}}}"),
            ("callbacks", "{\"event\":\"turns\",\"params\":{\"n\":2}}"),
            ("memoryUpdates", "{\"action\":\"write\",\"key\":\"k\",\"content\":\"c\",\"tier\":\"stored\"}"),
            ("memoryUpdates", "{\"action\":\"delete\",\"key\":\"k\"}"),
            ("operations", $"{{\"action\":\"launch\",\"option\":\"A\"}}"),
            ("operations", $"{{\"action\":\"launch\",\"objective\":{b},\"method\":\"sea\"}}"),
            ("operations", $"{{\"action\":\"launch\",\"objective\":{b},\"method\":\"air\"}}"),
            ("operations", $"{{\"action\":\"launch\",\"objective\":{b},\"method\":\"land\"}}"),
            ("operations", "{\"action\":\"cancel\",\"id\":\"op-1\"}"),
        ];
    }

    /// <summary>Yields every hostile reply the test runs.</summary>
    /// <remarks>
    /// <para>Purpose: Covers each top-level field with each bad value, each kind of row twice in a list, each key of each row (and of its order) with each bad value, and each bad value between two good rows, then adds replies with raw lone surrogates, a byte order mark, deep nesting, 500 rows and odd unit lists.</para>
    /// <para>When to use: By the test of wrong types.</para>
    /// <para>Expected outcome: One JSON text at a time, built lazily. The fixture gives the unit IDs and hex codes that the good rows hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The match whose units and codes the rows name.</param>
    private static IEnumerable<string> Replies(ReplyFixture fixture)
    {
        foreach (string bad in BadValues)
        {
            foreach (string field in new[] { "orders", "airStrikes", "ferryOrders", "airDrops", "missileLaunches", "productionOrders", "callbacks", "memoryUpdates", "operations", "holdAutomaticFireAgainst", "strategy", "propaganda", "exitBattle", "campaignTarget", "posture" })
            {
                yield return $"{{\"strategy\":\"x\",\"{field}\":{bad}}}";
            }
        }

        foreach ((string field, string row) in Rows(fixture))
        {
            yield return $"{{\"strategy\":\"x\",\"{field}\":[{row},{row}]}}";
            JsonObject parsed = (JsonObject)JsonNode.Parse(row)!;
            foreach (string key in parsed.Select(pair => pair.Key).ToArray())
            {
                foreach (string bad in BadValues.Where(value => !value.Contains("ud83d", StringComparison.Ordinal)))
                {
                    JsonObject copy = (JsonObject)parsed.DeepClone();
                    copy[key] = JsonNode.Parse(bad);
                    yield return $"{{\"strategy\":\"x\",\"{field}\":[{copy.ToJsonString()}]}}";
                    JsonObject nested = (JsonObject)parsed.DeepClone();
                    if (nested["order"] is JsonObject order)
                    {
                        foreach (string inner in order.Select(pair => pair.Key).ToArray())
                        {
                            order[inner] = JsonNode.Parse(bad);
                            yield return $"{{\"strategy\":\"x\",\"{field}\":[{nested.ToJsonString()}]}}";
                            nested = (JsonObject)parsed.DeepClone();
                            order = (JsonObject)nested["order"]!;
                        }
                    }
                }
            }

            foreach (string bad in BadValues)
            {
                yield return $"{{\"strategy\":\"x\",\"{field}\":[{row},{bad},{row}]}}";
            }
        }

        yield return "{\"orders\":[{\"action\":\"explicit_move\",\"unitId\":\"a\",\"unitId\":\"b\",\"destination\":\"AB\"}],\"orders\":[]}";
        yield return "{\"strategy\":\"\ud83d x\",\"orders\":[]}";
        yield return "{\"orders\":[{\"action\":\"explicit_move\",\"unitId\":\"\ud83d\",\"destination\":\"AB\"},{\"action\":\"\ud83d\",\"unitId\":\"\ude00\"}],\"callbacks\":[\"turns(\ud83d)\"],\"memoryUpdates\":[{\"key\":\"\ud83d\",\"content\":\"\ud83d\",\"tier\":\"stored\"}]}";
        yield return "{\"strategy\":\"\ud83d\",\"propaganda\":\"\ude00 \ud83d\"}";
        yield return "\uFEFF{\"strategy\":\"x\"}";
        yield return new string('[', 200) + new string(']', 200);
        yield return "{\"strategy\":" + new string('[', 100) + new string(']', 100) + "}";
        yield return "{\"orders\":[" + string.Join(',', Enumerable.Repeat("{\"action\":\"cancel_order\",\"unitId\":\"x\"}", 500)) + "]}";
        yield return "{\"strategy\":\"x\",\"orders\":[{\"action\":\"explicit_move\",\"unitIds\":[\"\",\" \",null,1,[],{}],\"destination\":\"AB\"}]}";
    }

    /// <summary>Runs every hostile reply through the reader, the application of its rows and choices, and the building of its orders, and expects no exception.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that untrusted model text can only be refused with a reason and never crash a consultation.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Each reply is read with production on and, when it is an envelope, applied in a fresh workspace and its refusals are counted. More than 1,000 replies run and none of them throws.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoWrongTypeInAnyFieldThrowsOutOfTheReplyPipeline()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        List<string> failures = [];
        int run = 0;
        foreach (string text in Replies(fixture))
        {
            run++;
            try
            {
                ConsultWorkspace workspace = fixture.Workspace();
                ReplyContext context = fixture.Context(false, true);
                ParsedReply? parsed = ReplyReader.Read(text, context);
                if (parsed is null)
                {
                    continue;
                }

                ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, parsed, context);
                var gates = new ReplyGates(true, true, false);
                ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, parsed, effects, gates);
                ReplyOutcome outcome = ReplyOrders.Build(workspace, parsed, effects, choices, gates);
                _ = RefusalCounts.Text(outcome.DropReasons);
            }
            catch (Exception exception)
            {
                failures.Add($"{exception.GetType().Name}: {exception.Message.Split('\n')[0]} <= {(text.Length > 220 ? text[..220] : text)}");
            }
        }

        Assert.True(run > 1000);
        Assert.True(failures.Count == 0, $"{failures.Count} of {run} replies threw:\n{string.Join("\n", failures.Take(15))}");
    }

    /// <summary>Checks that a raw half of a surrogate pair does not lose the reply.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript reads such a text, and so must the reader.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The reply is read and the half becomes U+FFFD.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARawLoneSurrogateIsReadAsAReplacementCharacter()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"strategy\":\"a\ud83db\",\"orders\":[]}");

        Assert.Equal("a\ufffdb", reply?.Strategy);
    }

    /// <summary>Checks that an array in the orders list is dropped with a reason, as an object with no fields is.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript counts an array as an object, so the reference gives it the reason of a row with no unit.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One dropped entry that names an undefined action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnArrayRowInTheOrdersIsDroppedWithAReason()
    {
        ParsedReply? reply = ReplyFixture.Create().Read("{\"orders\":[[1],7,null]}");

        OrderEntry.Dropped dropped = Assert.IsType<OrderEntry.Dropped>(Assert.Single(reply!.Orders));
        Assert.Equal("undefined entry dropped: requires unitId or unitIds", dropped.Reason);
        Assert.Equal(3, reply.ExpandedActorRowCount);
    }

    /// <summary>Checks that a next-line character is not white space for a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: JavaScript's white space does not hold U+0085, so the text keeps it.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The character stays and is not turned into a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANextLineCharacterStaysInABroadcast()
    {
        Assert.Equal("\u0085 a\u0085b c", ReplyReader.CleanPropaganda("\u0085 a\u0085b \u00a0 c"));
    }
}
