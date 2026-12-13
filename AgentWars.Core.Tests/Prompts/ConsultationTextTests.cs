using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Checks the messages that follow the situation in a consultation.</summary>
/// <remarks>
/// <para>Purpose: Proves the opening message against the 140 exports, and the other two requests by their words.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every opening message is equal to the exported one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ConsultationTextTests
{
    /// <summary>The fields of the repair schema in the order the test expects.</summary>
    /// <remarks>
    /// <para>Purpose: Names the fields whose positions the test compares.</para>
    /// <para>When to use: By the repair schema test.</para>
    /// <para>Expected outcome: Nine field names in canonical order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] RepairOrder = ["strategy", "airStrikes", "ferryOrders", "airDrops", "missileLaunches", "callbacks", "memoryUpdates", "productionOrders", "operations"];

    /// <summary>Rules that belong to the system prompt and must not repeat in an opening message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the opening short.</para>
    /// <para>When to use: By the test of the opening message.</para>
    /// <para>Expected outcome: Strings that never appear in an opening message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] SystemOwnedRules =
    [
        ProductionCaps.QueueGuidance,
        "when at least one controlled hex has availableUnitTypes and an empty queue, or a queue blocked at cap while another type can still be built",
        "Prefer setting queues on every eligible",
    ];

    /// <summary>The fields that every answer carries.</summary>
    /// <remarks>
    /// <para>Purpose: The expected field list with every gate off.</para>
    /// <para>When to use: By the field filter test.</para>
    /// <para>Expected outcome: Five names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] AlwaysPresent = ["strategy", "propaganda", "orders", "callbacks", "holdAutomaticFireAgainst"];

    /// <summary>The fields of an answer with every gate on.</summary>
    /// <remarks>
    /// <para>Purpose: The expected field list with every gate on.</para>
    /// <para>When to use: By the field filter test.</para>
    /// <para>Expected outcome: Fourteen names in canonical order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] EveryField = ["strategy", "propaganda", "orders", "airStrikes", "ferryOrders", "airDrops", "missileLaunches", "callbacks", "memoryUpdates", "productionOrders", "campaignTarget", "operations", "posture", "holdAutomaticFireAgainst"];

    /// <summary>Compares every exported opening message with the written one.</summary>
    /// <remarks>
    /// <para>Purpose: The parity check of the opening message.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference over 140 consultations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOpeningMessageIsTheReferences()
    {
        List<string> differences = [];
        int count = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                count++;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                CommanderView view = CommanderView.For(map, state, seat);
                string expected = ExportedConsultations.PromptMessage(step, 2).TrimEnd('\n').Split('\n')[^1];
                ImmutableArray<string> tools = [.. ToolLine().Matches(ExportedConsultations.Section(ExportedConsultations.SystemPrompt(step), "# Available Tools") ?? string.Empty).Select(match => match.Groups[1].Value)];
                ToolFlags flags = ToolGroups.FlagsFor(tools);
                IEnumerable<MatchUnit> own = view.Units.Where(unit => unit.Owner.Seat == seat);
                var envelope = new EnvelopeGates(own.Any(unit => unit.Type == UnitType.Air), flags.MemoryEnabled, flags.ProductionEnabled)
                {
                    IncludeMissileActions = own.Any(unit => unit.Type == UnitType.Missile),
                    IncludeStandingOrderActions = flags.OrdersEnabled,
                };
                var gates = new OpeningMessageGates(flags, envelope, true, true)
                {
                    HasProductionAttention = expected.Contains("Production attention flag", StringComparison.Ordinal),
                    HasCampaignOrders = expected.Contains("Campaign Orders", StringComparison.Ordinal),
                    HasOperationOptions = expected.Contains("Operation Options", StringComparison.Ordinal),
                };
                string got = ConsultationText.Opening(gates);
                if (!string.Equals(got, expected, StringComparison.Ordinal))
                {
                    differences.Add($"{name} {seatName}: got [{got}] expected [{expected}]");
                }
            }
        }

        Assert.Equal(140, count);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(3)));
    }

    /// <summary>Matches a numbered tool line of the exported prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the listed tools.</para>
    /// <para>When to use: By the test of the opening message.</para>
    /// <para>Expected outcome: A pattern whose first group is the tool name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?m)^\d+\. ([a-z_]+)\(")]
    private static partial Regex ToolLine();

    /// <summary>Checks that no opening message repeats a rule of the system prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's rule that the opening message restates nothing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: None of the owned rules appear in any sample.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpeningMessageNeverRestatesTheSystemRules()
    {
        EnvelopeGates all = new(true, true, true) { IncludeMissileActions = true };
        ToolFlags full = ToolGroups.FlagsFor(null);
        ToolFlags bare = new(false, false, false, false, false, false);
        foreach (OpeningMessageGates gates in new[]
        {
            new OpeningMessageGates(full, all, true, true) { HasProductionAttention = true, HasCampaignOrders = true, HasOperationOptions = true },
            new OpeningMessageGates(bare, all, true, false),
            new OpeningMessageGates(full, all, false, false),
        })
        {
            string message = ConsultationText.Opening(gates);
            foreach (string rule in SystemOwnedRules)
            {
                Assert.DoesNotContain(rule, message, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>Checks the request that follows the last tool round.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the words of the request.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The reference's two sentences with the round count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFinalOrdersRequestNamesTheRoundCount()
    {
        Assert.Equal(
            "You have used all 6 tool rounds, and tools are no longer available. Reply now with your final orders as one JSON object in the response format from the system prompt.",
            ConsultationText.FinalOrdersRequest(6));
    }

    /// <summary>Checks the repair request and its schema.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the field order of the repair schema and the absence of tail rows that a gate drops.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The schema lists the gated fields in the canonical order, and nothing else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRepairSchemaFollowsTheFieldOrderAndTheGates()
    {
        string plain = EnvelopeContract.RepairSchemaText(new EnvelopeGates(false, false, false) { IncludeStandingOrderActions = false });
        Assert.StartsWith("{\"strategy\":\"...\",\"propaganda\":\"...\",\"orders\":[{\"unitId\":\"a1-t1\",\"action\":\"explicit_move\",\"destination\":\"CG\"},{\"unitId\":\"a1-t1\",\"action\":\"ranged_attack\",\"targetHexCode\":\"CH\"}],\"callbacks\":", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("assign_order", plain, StringComparison.Ordinal);
        Assert.EndsWith("(orders[] only; no movementOrders/rangedAttacks; never a top-level array)", plain, StringComparison.Ordinal);
        string full = EnvelopeContract.RepairSchemaText(new EnvelopeGates(true, true, true) { IncludeMissileActions = true, IncludeOperations = true });
        int[] positions = [.. RepairOrder.Select(field => full.IndexOf($"\"{field}\":", StringComparison.Ordinal))];
        Assert.All(positions, position => Assert.True(position >= 0));
        Assert.Equal(positions.Order(), positions);
        Assert.StartsWith("Your previous response was not parseable JSON.", ConsultationText.RepairRequest(new EnvelopeGates(true, true, true)), StringComparison.Ordinal);
    }

    /// <summary>Checks which fields the gates keep.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the field filter.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The always present fields stay, the gated ones follow their flags, and holdAutomaticFireAgainst comes last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFieldFilterKeepsTheCanonicalOrder()
    {
        Assert.Equal(AlwaysPresent, EnvelopeContract.Fields(new EnvelopeGates(false, false, false)));
        ImmutableArray<string> every = EnvelopeContract.Fields(new EnvelopeGates(true, true, true) { IncludeMissileActions = true, IncludeCampaignTarget = true, IncludeOperations = true, IncludePosture = true });
        Assert.Equal(EveryField, every);
        Assert.Equal(every.Select(field => EnvelopeContract.FieldOrder.IndexOf(field)).Order(), every.Select(field => EnvelopeContract.FieldOrder.IndexOf(field)));
    }

    /// <summary>Checks the invalid output rules and the memory limits.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's cases on the rule texts.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air and missile sentences follow their flags, and the limits come from the engine's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheInvalidOutputRulesFollowTheGates()
    {
        string withAir = EnvelopeContract.InvalidOutputRules(new EnvelopeGates(true, false, false) { IncludeMissileActions = true }, false);
        Assert.Contains("More than one ranged or air action", withAir, StringComparison.Ordinal);
        Assert.Contains("Air units cannot be given march, patrol, or pursue orders.", withAir, StringComparison.Ordinal);
        Assert.Contains("Missiles cannot be given march", withAir, StringComparison.Ordinal);
        string without = EnvelopeContract.InvalidOutputRules(new EnvelopeGates(false, false, false), true);
        Assert.Contains("More than one ranged action", without, StringComparison.Ordinal);
        Assert.DoesNotContain("Air units cannot", without, StringComparison.Ordinal);
        Assert.DoesNotContain("top-level array", without, StringComparison.Ordinal);
        Assert.Equal(" Memory write keys are at most 64 characters and may contain only letters, digits, hyphen, and underscore; content is at most 500 characters.", EnvelopeContract.MemoryWriteLimits());
        Assert.Contains("Each response replaces the whole callbacks list", EnvelopeContract.CallbackContract(), StringComparison.Ordinal);
    }
}
