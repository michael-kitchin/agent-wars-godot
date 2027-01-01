using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Strength;
using AgentWars.Core.Briefings;
using AgentWars.Core.Combat;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The estimate_combat tool.</summary>
/// <remarks>
/// <para>Purpose: Ported from <c>executeEstimateCombat</c>, strategic mode. It predicts a ranged or melee engagement from the hit thresholds of both sides, without rolling a die.</para>
/// <para>When to use: Called by the tool runner, and by the Odds column of the best options.</para>
/// <para>Expected outcome: The expected hits and losses, the chances of a kill and a loss, and an assessment.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EstimateCombatTool
{
    /// <summary>The error text for a call with missing or malformed arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's usage message word for word, so a model sees the same correction as with the reference.</para>
    /// <para>When to use: Returned by <see cref="Run"/> when the engagement type, attackers or target hex cannot be read.</para>
    /// <para>Expected outcome: A text naming the three required arguments.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Usage = "estimate_combat requires engagementType (\"ranged\"|\"melee\"), attackers, and targetHex (briefing hex code).";

    /// <summary>Answers a call of estimate_combat.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the arguments, builds both sides and predicts the engagement.</para>
    /// <para>When to use: For each call of the tool.</para>
    /// <para>Expected outcome: The reference's answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments of the call.</param>
    /// <param name="workspace">The consultation's workspace.</param>
    public static JsonObject Run(JsonNode? arguments, ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Answering an estimate_combat call");
        string? engagement = ToolArguments.Text(arguments, "engagementType");
        HexCell? target = ToolArguments.Text(arguments, "targetHex") is { } code && ToolHexCodes.HasCodeShape(code) ? workspace.View.Codes.TryCell(code) : null;
        SideArgs? attackers = SideArgs.Read(ToolArguments.Find(arguments, "attackers"));
        if (engagement is not ("ranged" or "melee") || target is null || attackers is null)
        {
            return ToolArguments.Error(Usage);
        }

        if (attackers.Units.IsEmpty && attackers.Assumed.IsEmpty)
        {
            return ToolArguments.Error("attackers must have units (string[]) or assumed ({ type, count }[])");
        }

        return Estimate(workspace, engagement == "ranged", target.Value, attackers, SideArgs.Read(ToolArguments.Find(arguments, "defenders")));
    }

    /// <summary>Predicts one engagement.</summary>
    /// <remarks>
    /// <para>Purpose: The body of the reference's <c>executeEstimateCombat</c> once the arguments are read.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: The answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="ranged">True for ranged fire.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="args">The attackers of the call.</param>
    /// <param name="defenderArgs">The defenders of the call, or null.</param>
    private static JsonObject Estimate(ConsultWorkspace workspace, bool ranged, HexCell target, SideArgs args, SideArgs? defenderArgs)
    {
        if (!workspace.Map.Hexes.ContainsKey(target))
        {
            return ToolArguments.Error("Invalid hex position");
        }

        var field = new EstimateField(workspace, ranged, target);
        EstimateSide attackers = EstimateSides.Attackers(args, field);
        if (attackers.Error is { } attackerError)
        {
            return ToolArguments.Error(attackerError);
        }

        EstimateSide defenders = EstimateSides.Defenders(defenderArgs, field);
        if (defenders.Error is { } defenderError)
        {
            return ToolArguments.Error(defenderError);
        }

        int soak = Soak(field, defenders.Combat.FirstOrDefault()?.Owner);
        var answer = new JsonObject
        {
            ["status"] = "ok",
            ["error"] = null,
            ["engagementType"] = field.EngagementName,
            ["targetHex"] = workspace.View.Codes.Code(target),
            ["attackerSummary"] = new JsonObject { ["units"] = attackers.Summary, ["totalUnits"] = attackers.Combat.Length },
        };
        if (defenders.Combat.IsEmpty && defenders.Automatic && soak == 0)
        {
            return Uncontested(answer, field.Warnings);
        }

        return ranged ? Ranged(answer, field, (attackers, defenders), (!args.Units.IsEmpty, soak)) : Melee(answer, field, attackers, defenders, soak);
    }

    /// <summary>Predicts a ranged engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Real attackers may draw return fire from defenders in reach. Assumed attackers have no known place, so return fire is not evaluated.</para>
    /// <para>When to use: By <see cref="Estimate"/>.</para>
    /// <para>Expected outcome: The answer with the prediction and the reasoning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far.</param>
    /// <param name="field">The field of the call.</param>
    /// <param name="sides">The attackers and the defenders.</param>
    /// <param name="facts">Whether the call named its attackers, and the hits that fortifications absorb.</param>
    private static JsonObject Ranged(JsonObject answer, EstimateField field, (EstimateSide Attackers, EstimateSide Defenders) sides, (bool Real, int Soak) facts)
    {
        (EstimateSide attackers, EstimateSide defenders) = sides;
        (bool real, int soak) = facts;
        string? details = null;
        ImmutableArray<double> returnChances = [];
        if (real)
        {
            ImmutableArray<HexCell> attackerHexes = [.. attackers.Combat.Select(unit => unit.Cell).Distinct()];
            ImmutableArray<EstimateUnit> eligible = [.. defenders.Combat.Where(unit => field.CanReturnFire(unit, attackerHexes))];
            int? distance = attackerHexes.IsEmpty ? 0 : HexRange.Distance(field.Target, attackerHexes[0]);
            string label = distance is { } hops ? ReferenceNumbers.ToText(hops) : "unknown";
            string[] who = [.. eligible.Select(unit => $"{unit.Id} ({unit.TypeName}, {EstimateField.DescribeReach(unit.Type)}) can return fire - attacker at distance {label}{(unit.Type == UnitType.Air ? string.Empty : ", within range")}")];
            details = who.Length > 0 ? string.Join("; ", who) : null;
            returnChances = EngagementOdds.Chances(eligible.Select(unit => (unit with { WeatherPenalty = field.ReturnFirePenalty(unit) }).AttackThreshold()));
        }
        else
        {
            field.Warnings.Add("Using assumed attackers - return fire not evaluated (attacker position unknown)");
        }

        int attackerCount = attackers.Combat.Length;
        EngagementPrediction prediction = EngagementOdds.Predict(EngagementOdds.Chances(attackers.Combat.Select(unit => unit.AttackThreshold())), returnChances, (Ladder(attackers.Combat, true), Ladder(defenders.Combat, false)), soak);
        string lead = attackers.Combat.FirstOrDefault()?.TypeName ?? "attacker";
        int leadAttack = attackerCount > 0 ? attackers.Combat[0].AttackThreshold() : 0;
        double percent = ReferenceNumbers.Round(EngagementOdds.HitChance(leadAttack) * 100);
        string fragment = details is not null ? $" {details}." : string.Empty;
        string reasoning = $"{lead} attacks at value {leadAttack} ({ReferenceNumbers.ToText(percent)}% hit chance).{fragment} {Expected(prediction)}";
        return Finish(answer, field.Warnings, defenders, details, prediction, reasoning, null);
    }

    /// <summary>Predicts a melee engagement.</summary>
    /// <remarks>
    /// <para>Purpose: The roles are random, so the answer averages the case where the attackers roll attack values with the case where they roll defense values.</para>
    /// <para>When to use: By <see cref="Estimate"/>.</para>
    /// <para>Expected outcome: The answer with the prediction, the two role cases and the reasoning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far.</param>
    /// <param name="field">The field of the call.</param>
    /// <param name="attackers">The attackers.</param>
    /// <param name="defenders">The defenders.</param>
    /// <param name="soak">The hits that fortifications absorb.</param>
    private static JsonObject Melee(JsonObject answer, EstimateField field, EstimateSide attackers, EstimateSide defenders, int soak)
    {
        ImmutableArray<double> attackerAttack = EngagementOdds.Chances(attackers.Combat.Select(unit => unit.AttackThreshold()));
        ImmutableArray<double> attackerDefense = EngagementOdds.Chances(attackers.Combat.Select(unit => unit.DefenseThreshold()));
        ImmutableArray<double> defenderAttack = EngagementOdds.Chances(defenders.Combat.Select(unit => unit.AttackThreshold()));
        ImmutableArray<double> defenderDefense = EngagementOdds.Chances(defenders.Combat.Select(unit => unit.DefenseThreshold()));
        (ImmutableArray<int>, ImmutableArray<int>) ladders = (Ladder(attackers.Combat, false), Ladder(defenders.Combat, false));
        EngagementPrediction first = EngagementOdds.Predict(attackerAttack, defenderDefense, ladders, soak);
        EngagementPrediction second = EngagementOdds.Predict(attackerDefense, defenderAttack, ladders, soak);
        EngagementPrediction prediction = EngagementOdds.Average(first, second);
        var roles = new JsonObject { ["attackersRollAttack"] = Case(first), ["attackersRollDefense"] = Case(second) };
        string reasoning = "Melee roles are random: half the time the attackers roll attack values and the defenders roll defense values, "
            + $"otherwise the roles swap; this prediction averages both cases. {Expected(prediction)}";
        return Finish(answer, field.Warnings, defenders, null, prediction, reasoning, roles);
    }

    /// <summary>The units of one side that each number of hits destroys.</summary>
    /// <remarks>
    /// <para>Purpose: Return fire on a ranged attack goes to the hex with the most attackers alive, so attackers are grouped by hex there.</para>
    /// <para>When to use: Before a prediction.</para>
    /// <para>Expected outcome: The ladder of the side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The side's units.</param>
    /// <param name="byHex">Whether the units stand in their own hexes.</param>
    internal static ImmutableArray<int> Ladder(ImmutableArray<EstimateUnit> units, bool byHex)
    {
        ImmutableArray<HexCell> hexes = [.. units.Select(unit => unit.Cell).Distinct().Order()];
        return UnitStrength.DestroyedByHits([.. units.Select(unit => (byHex ? hexes.IndexOf(unit.Cell) : 0, unit.Type, unit.HitsLeft))]);
    }

    /// <summary>Finishes the answer for a target with no defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the empty defender summary and the uncontested prediction.</para>
    /// <para>When to use: When no defender stands at the target and nothing soaks hits.</para>
    /// <para>Expected outcome: The finished answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far.</param>
    /// <param name="warnings">The warnings so far.</param>
    internal static JsonObject Uncontested(JsonObject answer, List<string> warnings)
    {
        answer["defenderSummary"] = new JsonObject { ["units"] = new JsonArray(), ["totalUnits"] = 0, ["canReturnFire"] = false, ["returnFireDetails"] = null };
        answer["prediction"] = new JsonObject
        {
            ["trials"] = 0,
            ["attackerHitsExpected"] = 0,
            ["defenderHitsExpected"] = 0,
            ["attackerLossesExpected"] = 0,
            ["defenderLossesExpected"] = 0,
            ["probabilityDefenderEliminated"] = 0,
            ["probabilityAttackerLosesUnit"] = 0,
            ["probabilityAtLeastOneHit"] = 0,
            ["assessment"] = "uncontested",
            ["reasoning"] = "No defenders at target hex",
        };
        AddWarnings(answer, warnings);
        return answer;
    }

    /// <summary>Completes the answer with the defender summary and the prediction.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the last keys in the reference's order.</para>
    /// <para>When to use: By <see cref="Ranged"/> and <see cref="Melee"/>.</para>
    /// <para>Expected outcome: The finished answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far.</param>
    /// <param name="warnings">The warnings so far.</param>
    /// <param name="defenders">The defenders.</param>
    /// <param name="details">The return fire text, or null.</param>
    /// <param name="prediction">The prediction.</param>
    /// <param name="reasoning">The reasoning text.</param>
    /// <param name="roles">The role cases of a melee, or null.</param>
    internal static JsonObject Finish(JsonObject answer, List<string> warnings, EstimateSide defenders, string? details, EngagementPrediction prediction, string reasoning, JsonObject? roles)
    {
        answer["defenderSummary"] = new JsonObject
        {
            ["units"] = defenders.Summary,
            ["totalUnits"] = defenders.Combat.Length,
            ["canReturnFire"] = details is not null,
            ["returnFireDetails"] = details,
        };
        answer["prediction"] = new JsonObject
        {
            ["attackerHitsExpected"] = prediction.AttackerHitsExpected,
            ["defenderHitsExpected"] = prediction.DefenderHitsExpected,
            ["attackerLossesExpected"] = prediction.AttackerLossesExpected,
            ["defenderLossesExpected"] = prediction.DefenderLossesExpected,
            ["probabilityDefenderEliminated"] = prediction.ProbabilityDefenderEliminated,
            ["probabilityAttackerLosesUnit"] = prediction.ProbabilityAttackerLosesUnit,
            ["probabilityAtLeastOneHit"] = prediction.ProbabilityAtLeastOneHit,
            ["assessment"] = EngagementOdds.Category(prediction.ProbabilityDefenderEliminated, prediction.ProbabilityAttackerLosesUnit),
            ["reasoning"] = reasoning,
        };
        if (roles is not null)
        {
            answer["meleeRoleOutcomes"] = roles;
        }

        AddWarnings(answer, warnings);
        return answer;
    }

    /// <summary>Writes the five numbers of one role case.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>summarizeRoleCase</c>.</para>
    /// <para>When to use: By <see cref="Melee"/>.</para>
    /// <para>Expected outcome: The object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prediction">The case.</param>
    internal static JsonObject Case(EngagementPrediction prediction) => new()
    {
        ["probabilityDefenderEliminated"] = prediction.ProbabilityDefenderEliminated,
        ["probabilityAttackerLosesUnit"] = prediction.ProbabilityAttackerLosesUnit,
        ["probabilityAtLeastOneHit"] = prediction.ProbabilityAtLeastOneHit,
        ["attackerLossesExpected"] = prediction.AttackerLossesExpected,
        ["defenderLossesExpected"] = prediction.DefenderLossesExpected,
    };

    /// <summary>Writes the expected losses as a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: The reasoning ends with the losses to two decimals.</para>
    /// <para>When to use: By the reasoning of both engagements.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prediction">The prediction.</param>
    internal static string Expected(EngagementPrediction prediction) =>
        $"Expected outcome: {ReferenceNumbers.Fixed(prediction.AttackerLossesExpected, 2)} attacker losses, {ReferenceNumbers.Fixed(prediction.DefenderLossesExpected, 2)} defender losses.";

    /// <summary>Adds the warnings, when there are any.</summary>
    /// <remarks>
    /// <para>Purpose: The key is left out of an answer with no warnings.</para>
    /// <para>When to use: At the end of a call.</para>
    /// <para>Expected outcome: The <c>warnings</c> key or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer.</param>
    /// <param name="warnings">The warnings.</param>
    internal static void AddWarnings(JsonObject answer, List<string> warnings)
    {
        if (warnings.Count > 0)
        {
            answer["warnings"] = new JsonArray([.. warnings.Select(text => (JsonNode)text)]);
        }
    }

    /// <summary>Gives the hits that fortifications absorb for the defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>defenderSoakForEstimate</c>. Fortifications help the seat that controls the hex, and never the asking seat. Assumed defenders take the side of whoever controls the hex.</para>
    /// <para>When to use: By <see cref="Estimate"/>.</para>
    /// <para>Expected outcome: The fortified count of the hex, or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The field of the call.</param>
    /// <param name="defender">The owner of the first defender, or null.</param>
    private static int Soak(EstimateField field, Owner? defender)
    {
        CommanderView view = field.Workspace.View;
        Owner? controller = view.KnownController(field.Target) is { Seat: not null } known ? known : null;
        Owner? defending = defender ?? controller;
        if (defending is null || defending.Value.Seat == field.Workspace.Seat)
        {
            return 0;
        }

        return view.Perspective.Explored.Contains(field.Target) && controller == defending ? FortificationCombat.FortifiedCount(field.Workspace.State, field.Target) : 0;
    }
}
