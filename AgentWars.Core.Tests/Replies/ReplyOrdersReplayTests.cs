using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Consultations;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Replays every exported consultation that ended with an answer.</summary>
/// <remarks>
/// <para>Purpose: The recorded tool calls change a prepared workspace as they did in the reference, the last reply is applied, and the orders, the reasons and every table must be the exported ones.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No difference in any of the four exported matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyOrdersReplayTests
{
    /// <summary>The cause that the listed operation differences name.</summary>
    /// <remarks>
    /// <para>Purpose: Operations are planned with the enemy units in sight, so a reply that names another row of the Operation Options table launches another objective.</para>
    /// <para>When to use: In the lists of differences that this test checks.</para>
    /// <para>Expected outcome: The constant text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string OperationsInSight = "a reply names another objective because the seat plans with the enemy units it sees";

    /// <summary>Replays every successful exported consultation and compares the orders, the reasons and the tables with the export.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the reply pipeline gives the same orders, refusal reasons and state as the reference for the real model replies of four matches.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: 133 consultations are replayed (the 140 exported ones less the 7 whose call failed) and no difference is found, apart from the one islands consultation that the comment inside the test explains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedAnswerComesOutAsInTheReference()
    {
        List<string> differences = [];
        int replayed = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                JsonElement answer = step.Json.GetProperty("answer");
                if (!answer.TryGetProperty("success", out JsonElement success) || !success.GetBoolean())
                {
                    continue;
                }

                replayed++;
                differences.AddRange(Replay(name, map, start, names, step, answer));
            }
        }

        // One known difference: in the islands match, turn 4 of the second AI, two armored units march one hex further than the reference's route ends its first turn. The route is the same in both. The reference gives the armor a range of 1 on that turn, because the pathfinding session that the turn's operations tick built has units with no weather tags and the later routes of the seat reuse it (A Reference Bug the Port Does Not Copy, in doc/combat-rules-v4.md). The port reads the units' tags, so the armor has a range of 2. The golden tables do not say that the tick assigned an order that turn, so the port cannot copy the cache from them. Every other row of that consultation matches.
        differences.RemoveAll(line => line.StartsWith("islands turn 4 opponent2: moves differ", StringComparison.Ordinal));
        Assert.Equal(133, replayed);
        NamedDifferences.Check(StoredOperationDifferences.Reduce(differences),
            new NamedDifference("an AI unit whose move is refused stays aboard its carrier (the reply sends passenger a2-i2 from its port hex to 831865fffffffff, and the move check refuses it with: infantry can move at most 1 hex(es))", "europe turn 2 opponent2: cargo: the port has 2 rows and the reference 1; only the port [a2-i2|a2-n2], only the reference []"),
            new NamedDifference(OperationsInSight, "europe turn 7 opponent3 operations [opponent3-op7].objectiveH3: port \"831fb4fffffffff\", reference \"831f90fffffffff\""),
            new NamedDifference(OperationsInSight, "europe turn 7 opponent3 operations [opponent3-op7].landingH3: port \"83196bfffffffff\", reference \"831fb1fffffffff\""),
            new NamedDifference(OperationsInSight, "world turn 9 opponent operations [opponent-op9].objectiveH3: port \"811ebffffffffff\", reference \"8131bffffffffff\""));
    }

    /// <summary>Replays one consultation and lists how its result differs from the export.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the recorded tool calls on a prepared workspace, reads and applies each text reply, builds the orders from the last one and compares them with the exported plan.</para>
    /// <para>When to use: Once for each successful consultation.</para>
    /// <para>Expected outcome: The differences found: moves, ranged attacks, strikes, ferries, boardings, missiles and drops that differ, a list of reasons that differs, and the tables after the turn that differ once the plan is stored. One line says that the last reply could not be read when it is not an envelope.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the match.</param>
    /// <param name="map">The map of the match.</param>
    /// <param name="start">The opening state of the match.</param>
    /// <param name="names">The names of the seats in seat order.</param>
    /// <param name="step">The exported consultation.</param>
    /// <param name="answer">The answer of the consultation.</param>
    private static List<string> Replay(string name, GameMap map, MatchState start, string[] names, ExportedAiStep step, JsonElement answer)
    {
        int turn = step.Json.GetProperty("turn").GetInt32();
        string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
        string label = $"{name} turn {turn} {seatName}";
        MatchState state = AiStates.Build(map, start, names, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
        state = ConsultationReplayTests.ContactsTakenLikeTheReference(state, seat);
        ImmutableArray<string> listed = ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step));
        ToolFlags flags = ToolGroups.FlagsFor(listed);
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, flags.OrdersEnabled), seat);
        HashSet<string> enabled = [.. listed];
        List<JsonElement> replies = [];
        foreach (JsonElement exchange in step.Json.GetProperty("exchanges").EnumerateArray())
        {
            JsonElement reply = exchange.GetProperty("reply");
            if (reply.TryGetProperty("tool_calls", out JsonElement calls) && calls.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement call in calls.EnumerateArray())
                {
                    JsonElement function = call.GetProperty("function");
                    ToolRunner.Run(workspace, enabled, function.GetProperty("name").GetString() ?? string.Empty, function.GetProperty("arguments").GetString());
                }
            }
            else
            {
                replies.Add(reply);
            }
        }

        var gates = new ReplyGates(flags.OrdersEnabled, flags.MemoryEnabled, false);
        var context = new ReplyContext(workspace.View.Codes, workspace.View.Units, false, flags.ProductionEnabled);
        ReplyOutcome? outcome = null;
        for (int index = 0; index < replies.Count; index++)
        {
            string content = replies[index].TryGetProperty("content", out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() ?? string.Empty : string.Empty;
            ParsedReply? parsed = ReplyReader.Read(content, context);
            if (parsed is null)
            {
                continue;
            }

            ReplyRowEffects effects = ReplyApplication.ApplyRows(workspace, parsed, context);
            if (index == replies.Count - 1)
            {
                ReplyChoices choices = ReplyApplication.ApplyChoices(workspace, parsed, effects, gates);
                outcome = ReplyOrders.Build(workspace, parsed, effects, choices, gates);
            }
        }

        List<string> found = [];
        if (outcome is null)
        {
            found.Add($"{label}: the last reply could not be read");
            return found;
        }

        OrderSet wanted = AiOrderSets.PlanOf(answer);
        Same(found, label, "moves", outcome.Orders.Moves, wanted.Moves);
        Same(found, label, "ranged", outcome.Orders.RangedAttacks, wanted.RangedAttacks);
        Same(found, label, "strikes", outcome.Orders.AirStrikes, wanted.AirStrikes);
        Same(found, label, "ferries", outcome.Orders.Ferries, wanted.Ferries);
        Same(found, label, "boardings", outcome.Orders.Boardings, wanted.Boardings);
        Same(found, label, "missiles", outcome.Orders.MissileLaunches, wanted.MissileLaunches);
        Same(found, label, "drops", outcome.Orders.AirDrops, wanted.AirDrops);
        string[] reasons = answer.TryGetProperty("dropReasons", out JsonElement rows) ? [.. rows.EnumerateArray().Select(row => row.GetString() ?? string.Empty)] : [];
        if (!outcome.DropReasons.SequenceEqual(reasons, StringComparer.Ordinal))
        {
            int at = 0;
            while (at < reasons.Length && at < outcome.DropReasons.Length && reasons[at] == outcome.DropReasons[at])
            {
                at++;
            }

            found.Add($"{label}: reasons differ at {at} of {reasons.Length}/{outcome.DropReasons.Length}: wanted [{(at < reasons.Length ? reasons[at] : "-")}] got [{(at < outcome.DropReasons.Length ? outcome.DropReasons[at] : "-")}]");
        }

        ReplyOrders.StoreConsultedPlan(workspace, outcome);
        found.AddRange(AiComparison.Differences(label, map, workspace.State, names, step.After, AiComparison.AllTables));
        return found;
    }

    /// <summary>Adds a line when two lists of rows differ.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the replay one way to report the rows of each order kind.</para>
    /// <para>When to use: Once for each kind of order.</para>
    /// <para>Expected outcome: Nothing when the lists are equal, otherwise one line with the label, the kind, the first place they differ and the two rows there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="found">The list the line is added to.</param>
    /// <param name="label">The match, turn and seat.</param>
    /// <param name="what">The kind of order.</param>
    /// <param name="got">The rows the port gave.</param>
    /// <param name="wanted">The rows the export holds.</param>
    private static void Same<T>(List<string> found, string label, string what, ImmutableArray<T> got, ImmutableArray<T> wanted)
    {
        if (!got.SequenceEqual(wanted))
        {
            int at = 0;
            while (at < got.Length && at < wanted.Length && Equals(got[at], wanted[at]))
            {
                at++;
            }

            found.Add($"{label}: {what} differ at {at} of {wanted.Length}/{got.Length}: wanted [{(at < wanted.Length ? wanted[at] : "-")}] got [{(at < got.Length ? got[at] : "-")}]");
        }
    }
}
