using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings.Options;

/// <summary>Compares the operational map with its table to the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: The whole <c>## Operational Map</c> section, table rows and odds included, must match in every situation.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All 140 situations match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BestOptionsTableTests
{
    [Fact]
    public void EveryExportedSectionIsEqual()
    {
        int compared = 0;
        int withTable = 0;
        List<string> differences = [];
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                string? wanted = Enumerable.Range(0, step.Json.GetProperty("prompt").GetArrayLength())
                    .Select(position => ExportedConsultations.Section(ExportedConsultations.PromptMessage(step, position), "## Operational Map"))
                    .FirstOrDefault(text => text is not null);
                if (wanted is null)
                {
                    continue;
                }

                wanted = "## Operational Map\n" + wanted;
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                bool ordersEnabled = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step))).OrdersEnabled;
                var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, ordersEnabled), seat);
                CampaignPlan? plan = ordersEnabled ? CampaignObjectiveFlow.PlanFor(workspace.View) : null;
                var odds = new BestOptionsOdds(workspace);
                string mine = BestOptionsTable.Section(workspace.View, plan, wanted.Contains("Call get_map(", StringComparison.Ordinal), odds.Resolve).TrimEnd();
                compared++;
                withTable += wanted.Contains("### Best Options This Turn", StringComparison.Ordinal) ? 1 : 0;
                if (!string.Equals(mine, wanted.TrimEnd(), StringComparison.Ordinal))
                {
                    differences.Add($"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}:\n{FirstDifference(wanted.TrimEnd(), mine)}");
                }
            }
        }

        Assert.Equal(140, compared);
        Assert.Equal(139, withTable);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First:\n" + string.Join("\n=====\n", differences.Take(3)));
    }

    [Fact]
    public void ActionsAreLabelledInTheFixedOrder()
    {
        Assert.Equal(["air strike", "ranged", "move/melee"], BestOptionsTable.Labels("move/melee, ranged attack, air strike"));
        Assert.Equal(["advance"], BestOptionsTable.Labels("advance"));
        Assert.Equal(["odd"], BestOptionsTable.Labels("odd"));
    }

    [Fact]
    public void AUnitKeepsItsFiveBestRowsEnemiesFirst()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell[] cells = [.. fixture.Map.Hexes.Keys.Take(8)];
        ImmutableArray<OptionTableRow> rows = [.. cells.Select((cell, index) => new OptionTableRow(OptionBucket.Other, "h1-i1", OptionRows.MoveMelee, cell, index + 1, ActionIndex.Dash, ActionIndex.Dash, index == 7 ? 2 : 0, 0))];
        OptionTableRow[] kept = [.. BestOptionsTable.TopRows(rows)];
        Assert.Equal(BestOptionsTable.RowsPerUnit, kept.Length);
        Assert.Equal(cells[7], kept[0].Target);
        Assert.Equal(cells[0], kept[1].Target);
    }

    private static string FirstDifference(string wanted, string mine)
    {
        string[] left = wanted.Split('\n');
        string[] right = mine.Split('\n');
        for (int index = 0; index < Math.Max(left.Length, right.Length); index++)
        {
            string a = index < left.Length ? left[index] : "(none)";
            string b = index < right.Length ? right[index] : "(none)";
            if (a != b)
            {
                return $"line {index}\nwanted: {a}\ngot:    {b}";
            }
        }

        return "same lines";
    }

}
