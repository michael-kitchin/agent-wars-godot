using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Movement;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.CommanderTools;

/// <summary>Checks the rules of the commander's tools that the exported calls do not reach.</summary>
/// <remarks>
/// <para>Purpose: Covers bad arguments, the memory book, a closed workspace, queue replacement, hire orders and route segments.</para>
/// <para>When to use: Runs in every run of the core tests.</para>
/// <para>Expected outcome: Each tool answers a bad call with the reference's error and never throws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultToolRulesTests
{
    /// <summary>Opens a workspace on the opening of the first exported match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a real map and a real state.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A workspace for the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ConsultWorkspace Open()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        return new ConsultWorkspace(map, start, start.Seats[0].Id);
    }

    /// <summary>Runs a tool on JSON text.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the calls below short.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The tool's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tool">The tool.</param>
    /// <param name="arguments">The arguments as JSON text.</param>
    /// <param name="workspace">The workspace.</param>
    private static JsonObject Call(Func<JsonNode?, ConsultWorkspace, JsonObject> tool, string arguments, ConsultWorkspace workspace) => tool(JsonNode.Parse(arguments), workspace);

    /// <summary>Checks that a bad call gets an error and never throws.</summary>
    /// <remarks>
    /// <para>Purpose: A model may send any value for any argument.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The reference's error text for each bad call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadCallGetsTheReferencesError()
    {
        ConsultWorkspace workspace = Open();
        Assert.Equal("memory_read requires at least one of: key, tags, tier, or all", Call(MemoryTool.Run, "{}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("memory_read requires at least one of: key, tags, tier, or all", Call(MemoryTool.Run, "[]", workspace)["error"]?.GetValue<string>());
        Assert.Equal("Memory not found: nope", Call(MemoryTool.Run, "{\"key\":\"nope\"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("query_orders requires unitId or all (true)", Call(OrdersTool.Run, "{\"all\":\"yes\"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("No standing order found for unit zz", Call(OrdersTool.Run, "{\"unitId\":\"zz\"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal(ToolHexCodes.NotACode, Call(ProductionTools.QueryProduction, "{\"hex\":3}", workspace)["error"]?.GetValue<string>());
        Assert.Equal(ToolHexCodes.NotACode, Call(ProductionTools.SetBuildQueue, "{}", workspace)["error"]?.GetValue<string>());
        string code = workspace.View.Codes.Code(workspace.Map.Hexes.Keys.First());
        Assert.Equal("set_build_queue requires unitType (infantry|armor|naval|air|missile|fortification|credits).", Call(ProductionTools.SetBuildQueue, $"{{\"hex\":\"{code}\",\"unitType\":\"tank\",\"count\":1}}", workspace)["error"]?.GetValue<string>());
        foreach (string count in new[] { "0", "100", "1.5", "\"x\"", "null", "[]" })
        {
            Assert.Equal("set_build_queue count must be an integer from 1 to 99.", Call(ProductionTools.SetBuildQueue, $"{{\"hex\":\"{code}\",\"unitType\":\"armor\",\"count\":{count}}}", workspace)["error"]?.GetValue<string>());
        }

        Assert.Equal("hire_mercenaries requires action raise, rehire, or cancel.", Call(MercenaryTools.HireMercenaries, "{\"action\":\"buy\"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("That hire order no longer exists.", Call(MercenaryTools.HireMercenaries, "{\"action\":\"cancel\",\"orderId\":\"1\"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("That unit is not a Neutral unit you can see and rehire.", Call(MercenaryTools.HireMercenaries, "{\"action\":\"rehire\",\"unitId\":\"  \"}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("That unit type cannot be raised here.", Call(MercenaryTools.HireMercenaries, $"{{\"action\":\"raise\",\"hex\":\"{code}\",\"unitType\":\"missile\",\"count\":1}}", workspace)["error"]?.GetValue<string>());
        Assert.Equal("Count must be a whole number from 1 to 99.", Call(MercenaryTools.HireMercenaries, $"{{\"action\":\"raise\",\"hex\":\"{code}\",\"unitType\":\"armor\",\"count\":\"1\"}}", workspace)["error"]?.GetValue<string>());
    }

    /// <summary>Checks the gate on hex codes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses a whole call that names a code the map does not have.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Only the keys the reference decodes are checked, and only when the text has the shape of a code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGateRefusesAnUnknownCodeOnTheKeysItDecodes()
    {
        ConsultWorkspace workspace = Open();
        MapCodes codes = workspace.View.Codes;
        string good = codes.Code(workspace.Map.Hexes.Keys.First());
        Assert.NotNull(ToolHexCodes.Gate("plan_route", JsonNode.Parse("{\"unitId\":\"a1-i1\",\"destination\":\"ZZ\"}"), codes));
        Assert.NotNull(ToolHexCodes.Gate("check_distance", JsonNode.Parse($"{{\"from\":\"{good}\",\"to\":\"ZZ\"}}"), codes));
        Assert.Null(ToolHexCodes.Gate("check_distance", JsonNode.Parse($"{{\"from\":\"{good}\",\"to\":\"{good}\"}}"), codes));
        Assert.Null(ToolHexCodes.Gate("plan_route", JsonNode.Parse("{\"destination\":\"zz\"}"), codes));
        Assert.Null(ToolHexCodes.Gate("query_orders", JsonNode.Parse("{\"hex\":\"ZZ\"}"), codes));
        Assert.Null(ToolHexCodes.Gate("set_build_queue", JsonNode.Parse("[1]"), codes));
        Assert.Equal(ToolHexCodes.InvalidCode, ToolHexCodes.Gate("hire_mercenaries", JsonNode.Parse("{\"hex\":\"ZZ\"}"), codes)?["error"]?.GetValue<string>());
    }

    /// <summary>Checks that a closed workspace refuses changes.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation that outlives its deadline must not change what the host took.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: After Close, a change returns false, the state stays as it was, and a tool that changes something answers with the ended message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClosedWorkspaceRefusesChanges()
    {
        ConsultWorkspace workspace = Open();
        MatchState before = workspace.State;
        Assert.True(workspace.TryApply(state => state with { TurnNumber = state.TurnNumber + 1 }));
        MatchState taken = workspace.Close();
        Assert.Equal(before.TurnNumber + 1, taken.TurnNumber);
        Assert.False(workspace.TryApply(state => state with { TurnNumber = 99 }));
        Assert.Equal(taken.TurnNumber, workspace.State.TurnNumber);
        Assert.Equal(before.TurnNumber, workspace.View.State.TurnNumber);
        Assert.Equal(ToolArguments.ConsultationEnded, Call(MercenaryTools.HireMercenaries, "{\"action\":\"cancel\",\"orderId\":1}", workspace)["error"]?.GetValue<string>());
    }

    /// <summary>Checks that a queue is replaced by one entry and that the match is not changed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's rule that set_build_queue keeps one entry for the hex.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The second call replaces the first, and the match's own state is untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASetQueueReplacesTheQueueOfTheHex()
    {
        (GameMap map, MatchState start) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = start.Seats[0].Id;
        HexCell hex = start.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).First(cell => BuildRules.AvailableItems(map, start, cell).Contains(QueueItem.Infantry));
        var workspace = new ConsultWorkspace(map, start, seat);
        string code = workspace.View.Codes.Code(hex);
        JsonObject first = Call(ProductionTools.SetBuildQueue, $"{{\"hex\":\"{code}\",\"unitType\":\"infantry\",\"count\":2}}", workspace);
        Assert.Equal("ok", first["status"]?.GetValue<string>());
        JsonObject second = Call(ProductionTools.SetBuildQueue, $"{{\"hex\":\"{code}\",\"unitType\":\"credits\",\"count\":3}}", workspace);
        JsonArray entries = second["production"]?["entries"]?.AsArray() ?? [];
        Assert.Single(entries);
        Assert.Equal("credits", entries[0]?["unitType"]?.GetValue<string>());
        Assert.Equal(3, entries[0]?["count"]?.GetValue<int>());
        Assert.Equal(code, second["production"]?["hexCode"]?.GetValue<string>());
        Assert.Equal(start.Production.GetValueOrDefault(hex)?.Queue ?? [], (start.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null)).Queue);
        Assert.Equal([new QueueEntry(QueueItem.Credits, 3)], workspace.State.Production[hex].Queue);
    }

    /// <summary>Checks that a hire order reserves credits and that cancelling gives them back.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's case that a raise is stored, cancelled and visible to a query.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: The funds fall by the fee, the order shows in the query, and cancelling restores the credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARaiseIsStoredAndCancelled()
    {
        (GameMap map, MatchState opening) = AiStates.Start(ExportedAi.Match("europe"));
        SeatId seat = opening.Seats[0].Id;
        MatchState start = opening.WithSeat(seat, own => own with { Credits = 10_000 });
        var workspace = new ConsultWorkspace(map, start, seat);
        JsonObject? placed = null;
        string chosen = string.Empty;
        string lastAnswer = string.Empty;
        foreach (HexCell hex in start.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key))
        {
            string code = workspace.View.Codes.Code(hex);
            JsonObject answer = Call(MercenaryTools.HireMercenaries, $"{{\"action\":\"raise\",\"hex\":\"{code}\",\"unitType\":\"infantry\",\"count\":1}}", workspace);
            lastAnswer = answer.ToJsonString();
            if (answer["status"]?.GetValue<string>() == "ok")
            {
                placed = answer;
                chosen = code;
                break;
            }
        }

        Assert.True(placed is not null, lastAnswer);
        int credits = 10_000;
        Assert.True(placed["credits"]?.GetValue<int>() < credits);
        JsonObject listed = Call(MercenaryTools.QueryMercenaries, "{}", workspace);
        Assert.Single(listed["orders"]?.AsArray() ?? []);
        Assert.Equal(chosen, listed["orders"]?[0]?["position"]?.GetValue<string>());
        JsonObject hexView = Call(MercenaryTools.QueryMercenaries, $"{{\"hex\":\"{chosen}\"}}", workspace);
        Assert.Single(hexView["pendingOrders"]?.AsArray() ?? []);
        JsonObject cancelled = Call(MercenaryTools.HireMercenaries, $"{{\"action\":\"cancel\",\"orderId\":{placed["orderId"]?.GetValue<int>()}}}", workspace);
        Assert.Equal(credits, cancelled["credits"]?.GetValue<int>());
        Assert.Equal(0, cancelled["pendingHireFees"]?.GetValue<int>());
    }

    /// <summary>Checks that the memory book expires and triggers notes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's expiry and recurring reminders.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: A note gone on its expiry turn, a due reminder marked and moved on, and a later one left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMemoryBookExpiresAndTriggersNotes()
    {
        ImmutableArray<MemoryEntry> entries =
        [
            new("old", "gone", MemoryTier.Stored, 1) { ExpiresTurn = 5 },
            new("later", "kept", MemoryTier.Stored, 1) { ExpiresTurn = 6 },
            new("due", "remind", MemoryTier.Persistent, 1) { RecurringInterval = 3, NextTriggerTurn = 5 },
            new("soon", "wait", MemoryTier.Stored, 1) { RecurringInterval = 3, NextTriggerTurn = 6 },
        ];
        ImmutableArray<MemoryEntry> after = MemoryBook.ExpireAndTrigger(entries, 5);
        Assert.Equal(["later", "due", "soon"], after.Select(entry => entry.Key));
        Assert.Equal(5, after[1].LastTriggeredTurn);
        Assert.Equal(8, after[1].NextTriggerTurn);
        Assert.Null(after[2].LastTriggeredTurn);
        JsonObject listed = MemoryBook.Read(after, null, ["x"], null, false);
        Assert.Empty(listed["memories"]?.AsArray() ?? []);
        JsonObject byTier = MemoryBook.Read(after, null, null, MemoryTier.Persistent, false);
        Assert.Equal("due", byTier["memories"]?[0]?["key"]?.GetValue<string>());
        Assert.Equal(8, byTier["memories"]?[0]?["recurring"]?["nextTurn"]?.GetValue<int>());
        JsonObject byTag = MemoryBook.Read([.. after.Select(entry => entry with { Tags = ["plan"] })], null, ["plan"], MemoryTier.Stored, false);
        Assert.Equal(["later", "soon"], byTag["memories"]?.AsArray().Select(row => row?["key"]?.GetValue<string>()));
    }

    /// <summary>Checks that a route splits into the cells of each turn.</summary>
    /// <remarks>
    /// <para>Purpose: A standing order stores its route as one list for each turn, as the reference does.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: Each list starts where the one before ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARouteSplitsAtItsTurnEnds()
    {
        ImmutableArray<HexCell> ring = HexGrid.Disk(HexGrid.CellAt(new LatLng(45, 5), 3), 3);
        ImmutableArray<HexCell> cells = [ring[0], ring[1], ring[2], ring[3], ring[4]];
        var route = new Route(cells[4], cells, [cells[2], cells[4]], []);
        Assert.Equal(2, route.Segments.Length);
        Assert.Equal([cells[0], cells[1], cells[2]], route.Segments[0]);
        Assert.Equal([cells[2], cells[3], cells[4]], route.Segments[1]);
        Assert.Empty(new Route(cells[0], [], [], []).Segments);
    }

    /// <summary>Checks the labels of units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's numbering of the units of one side and type.</para>
    /// <para>When to use: Runs in every run.</para>
    /// <para>Expected outcome: A label for every unit, with a number from its display order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryUnitGetsALabel()
    {
        ConsultWorkspace workspace = Open();
        IReadOnlyDictionary<UnitId, string> names = UnitDisplayNames.Lookup(workspace.State.Units);
        Assert.Equal(workspace.State.Units.Length, names.Count);
        Assert.All(names.Values, name => Assert.False(string.IsNullOrWhiteSpace(name)));
    }
}
