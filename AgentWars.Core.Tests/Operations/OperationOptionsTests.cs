using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Compares the operation candidates with the Operation Options tables the reference briefed.</summary>
/// <remarks>
/// <para>Purpose: Proves the rows, their order, their method, the units and ships, the turns, the defenders, the reinforcers and the city facts of every exported situation that has the table.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every consultation that briefed a table gets the same rows, and every consultation that briefed none gets no row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class OperationOptionsTests
{
    /// <summary>Lists the candidates of every consultation and compares them with the briefed table.</summary>
    /// <remarks>
    /// <para>Purpose: The situations are rebuilt from the exported tables, so the comparison covers the slots, the protected units, the posture's order and the campaign reserve.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: An assertion failure that lists the first differences.</para>
    /// </remarks>
    [Fact]
    public void EveryBriefedTableIsTheReferences()
    {
        List<string> differences = [];
        HashSet<string> explained = new(StringComparer.Ordinal);
        void Report(string text)
        {
            string at = text[..text.IndexOf(':', StringComparison.Ordinal)];
            if (OptionRowDifferences.Applies(at))
            {
                explained.Add(at);
            }
            else
            {
                differences.Add(text);
            }
        }

        int tables = 0;
        int rows = 0;
        int none = 0;
        int quiet = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in ExportedConsultations.Consultations(match))
            {
                bool ordersEnabled = ToolGroups.FlagsFor(ExportedPromptFacts.ListedTools(ExportedConsultations.SystemPrompt(step))).OrdersEnabled;
                if (!ordersEnabled)
                {
                    continue;
                }

                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                MatchState prepared = ConsultPreparation.Prepare(map, state, seat, ordersEnabled);
                CommanderView view = CommanderView.For(map, prepared, seat);
                ImmutableArray<OperationCandidate> candidates = OperationCandidates.ForSeat(new OperationCandidateRequest
                {
                    View = view,
                    Active = prepared.Seats.First(candidate => candidate.Id == seat).Memory.Operations,
                    IncludeLand = true,
                });
                string prompt = ExportedConsultations.PromptMessage(step, 2);
                if (!prompt.Contains("\n## Active Operations", StringComparison.Ordinal) && ExportedConsultations.Section(prompt, "## Campaign Objective") is null)
                {
                    quiet++;
                    continue;
                }

                string? section = ExportedConsultations.Section(prompt, "### Operation Options");
                string[] briefed = section is null ? [] : [.. section.Split('\n').Where(line => line.StartsWith("| ", StringComparison.Ordinal)).Skip(2)];
                if (briefed.Length == 0)
                {
                    none++;
                    if (candidates.Length != 0)
                    {
                        Report($"{label}: the port lists {candidates.Length} rows and the reference none");
                    }

                    continue;
                }

                tables++;
                rows += briefed.Length;
                string? difference = Compare(MapCodes.For(map), [.. candidates.Take(OperationRules.OptionLetters.Length)], briefed);
                if (difference is not null)
                {
                    Report($"{label}: {difference}");
                }
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));

        // Operations are planned with the enemy units in sight, so the rows of exactly these 23 consultations differ from Electron's. A listed one that no longer differs, and an unlisted one that does, both fail.
        Assert.Equal([.. OptionRowDifferences.All.Where(label => label.StartsWith("europe ", StringComparison.Ordinal) || label.StartsWith("world ", StringComparison.Ordinal)).Order(StringComparer.Ordinal)], [.. explained.Order(StringComparer.Ordinal)]);
        Assert.Equal(23, explained.Count);
        Assert.True(tables > 0, "no exported situation has an Operation Options table");
        Assert.True(rows >= tables && quiet + none > 0);
    }

    /// <summary>Compares the rows of one table.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each briefed row and checks it against the candidate in the same place.</para>
    /// <para>When to use: By the table comparison.</para>
    /// <para>Expected outcome: Null when the rows agree, else the first difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The map's hex codes.</param>
    /// <param name="candidates">The candidates the port listed.</param>
    /// <param name="briefed">The table rows, without the header.</param>
    private static string? Compare(MapCodes codes, ImmutableArray<OperationCandidate> candidates, string[] briefed)
    {
        if (candidates.Length != briefed.Length)
        {
            return $"the port lists {string.Join(',', candidates.Select(candidate => codes.Code(candidate.Objective) + candidate.Method))} and the reference {briefed.Length} rows: {string.Join(" / ", briefed.Select(row => row[..Math.Min(40, row.Length)]))}";
        }

        for (int index = 0; index < briefed.Length; index++)
        {
            string[] cells = [.. briefed[index].Trim('|').Split(" | ").Select(cell => cell.Trim())];
            OperationCandidate candidate = candidates[index];
            string mine = Facts(codes, index, candidate);
            string wanted = Wanted(cells);
            if (!string.Equals(mine, wanted, StringComparison.Ordinal))
            {
                return $"row {index}: port [{mine}] but wanted [{wanted}]";
            }
        }

        return null;
    }

    /// <summary>Writes the facts of a candidate in the form of <see cref="Wanted"/>.</summary>
    /// <remarks>
    /// <para>Purpose: One text for the facts that both sides must agree on.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: The letter, the objective, the method, the units, the carriers, the turns, the defenders, the reinforcers, the fortified cells and the city facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The map's hex codes.</param>
    /// <param name="index">The row's place.</param>
    /// <param name="candidate">The candidate.</param>
    internal static string Facts(MapCodes codes, int index, OperationCandidate candidate)
    {
        bool land = candidate.Method == OperationChoiceMethod.Land;
        return string.Join(
            ' ',
            OperationRules.OptionLetters[index],
            codes.Code(candidate.Objective),
            candidate.Method.ToString().ToLowerInvariant(),
            land ? "-" : candidate.Units.Length,
            land ? "-" : candidate.Carriers.Length,
            candidate.EtaTurns,
            candidate.Defenders,
            candidate.Reinforcers,
            candidate.KnownFortifiedCount,
            candidate.UrbanCells,
            candidate.InEnemyHome ? "home" : "away");
    }

    /// <summary>Reads the same facts from a briefed row.</summary>
    /// <remarks>
    /// <para>Purpose: Parses the cost, risk and impact cells with the reference's wording.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: The facts in the form of <see cref="Facts"/>, or a note that a cell has another form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The seven cells of the row.</param>
    internal static string Wanted(string[] cells)
    {
        Match impact = ImpactCell().Match(cells[4]);
        Match risk = RiskCell().Match(cells[6]);
        if (!impact.Success || !risk.Success)
        {
            return "unreadable impact or risk: " + cells[4] + " / " + cells[6];
        }

        string units;
        string carriers;
        string turns;
        if (cells[2] == "land")
        {
            Match march = MarchCell().Match(cells[5]);
            units = "-";
            carriers = "-";
            turns = march.Groups[1].Value;
        }
        else
        {
            Match cost = CostCell().Match(cells[5]);
            if (!cost.Success)
            {
                return "unreadable cost: " + cells[5];
            }

            units = cost.Groups[1].Success ? cost.Groups[1].Value : "1";
            carriers = cost.Groups[2].Success ? cost.Groups[2].Value : "1";
            turns = cost.Groups[3].Value;
        }

        return string.Join(' ', cells[0], cells[1], cells[2], units, carriers, turns, risk.Groups[1].Value, risk.Groups[2].Value, risk.Groups[4].Success ? risk.Groups[4].Value : "0", impact.Groups[1].Value, impact.Groups[2].Success ? "home" : "away");
    }

    /// <summary>Matches the impact cell of the options table.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the city cells and whether the objective lies in an enemy home.</para>
    /// <para>When to use: Used when a table row is turned into text for comparison.</para>
    /// <para>Expected outcome: Group 1 is the city count and group 2 is set for an enemy home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^(\d+) city cells?(, in an enemy home region)?$")]
    private static partial Regex ImpactCell();

    /// <summary>Matches the risk cell of the options table.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the enemies near the objective, the reinforcements and the fortified cells.</para>
    /// <para>When to use: Used when a table row is turned into text for comparison.</para>
    /// <para>Expected outcome: Group 1 is the nearby enemies, group 2 the reinforcements, group 3 the turns, and group 4 the optional fortified cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^(\d+) enemy units? within 2 hexes; (\d+) more can reach it in (\d+) turns?(?:; (\d+) fortified cells?)?$")]
    private static partial Regex RiskCell();

    /// <summary>Matches the cost cell of a land row.</summary>
    /// <remarks>
    /// <para>Purpose: A land operation lists the campaign units and their march time.</para>
    /// <para>When to use: Used for land rows.</para>
    /// <para>Expected outcome: Group 1 is the number of turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^your campaign units, about (\d+) turns' march$")]
    private static partial Regex MarchCell();

    /// <summary>Matches the cost cell of a sea or air row.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the ground units, the ships or air units, and the turns.</para>
    /// <para>When to use: Used for sea and air rows.</para>
    /// <para>Expected outcome: Groups 1 and 2 are the counts when the cell has them, and group 3 is the turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^(?:(\d+) of \d+ ground units?|1 ground unit), (?:(\d+) of \d+ (?:ships?|air units?)|1 (?:ship|air unit)), about (\d+) turns?$")]
    private static partial Regex CostCell();
}
