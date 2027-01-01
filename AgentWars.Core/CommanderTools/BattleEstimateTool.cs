using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json.Nodes;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The estimate_combat tool of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>executeEstimateCombat</c> with the tactical theater: odds for a ranged or melee engagement between sub-units under battle range, cover, weather and bonus rules.</para>
/// <para>When to use: When a battle consultation calls estimate_combat.</para>
/// <para>Expected outcome: The reference's answer, with cells written as the battle's codes. Air strikes are refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleEstimateTool
{
    /// <summary>The refusal for a call that lacks its basic arguments.</summary>
    /// <remarks>
    /// <para>Purpose: Matches the strategic wording.</para>
    /// <para>When to use: When the engagement, the attackers or the target is missing.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Usage = "estimate_combat requires engagementType (\"ranged\"|\"melee\"), attackers, and targetHex (briefing hex code).";

    /// <summary>The refusal for an air attacker.</summary>
    /// <remarks>
    /// <para>Purpose: The battle estimate covers ground and naval attacks only.</para>
    /// <para>When to use: When an attacker is an air unit.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AirRefusal = "estimate_combat does not cover air strikes in battle; it predicts ranged and melee attacks by ground and naval units only.";

    /// <summary>Answers an estimate_combat call in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the arguments, builds both sides and writes the prediction.</para>
    /// <para>When to use: When a battle consultation calls estimate_combat.</para>
    /// <para>Expected outcome: The answer or an error object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="view">The battle view</param>
    public static JsonObject Run(JsonNode? arguments, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Answering an estimate_combat call in battle {0}", view.Battle.Id);
        string? engagement = ToolArguments.Text(arguments, "engagementType");
        HexCell? target = ToolArguments.Text(arguments, "targetHex") is { } code && ToolHexCodes.HasCodeShape(code) ? view.Area.TryCell(code) : null;
        SideArgs? attackers = SideArgs.Read(ToolArguments.Find(arguments, "attackers"));
        if (engagement is not ("ranged" or "melee") || target is null || attackers is null)
        {
            return ToolArguments.Error(Usage);
        }

        if (attackers.Units.IsEmpty && attackers.Assumed.IsEmpty)
        {
            return ToolArguments.Error("attackers must have units (string[]) or assumed ({ type, count }[])");
        }

        var field = new BattleEstimateField(view, engagement == "ranged", target.Value);
        EstimateSide attackerSide = Attackers(attackers, field);
        if (attackerSide.Error is { } attackerError)
        {
            return ToolArguments.Error(attackerError);
        }

        EstimateSide defenderSide = Defenders(SideArgs.Read(ToolArguments.Find(arguments, "defenders")), field);
        if (defenderSide.Error is { } defenderError)
        {
            return ToolArguments.Error(defenderError);
        }

        int soak = field.Soak(defenderSide.Combat.FirstOrDefault()?.Owner);
        var answer = new JsonObject
        {
            ["status"] = "ok",
            ["error"] = null,
            ["engagementType"] = field.EngagementName,
            ["targetHex"] = view.Area.TryCode(field.Target),
            ["attackerSummary"] = new JsonObject { ["units"] = attackerSide.Summary, ["totalUnits"] = attackerSide.Combat.Length },
        };
        if (defenderSide.Combat.IsEmpty && defenderSide.Automatic && soak == 0)
        {
            return EstimateCombatTool.Uncontested(answer, field.Warnings);
        }

        return field.Ranged
            ? Ranged(answer, field, (attackerSide, defenderSide), (!attackers.Units.IsEmpty, soak))
            : Melee(answer, field, attackerSide, defenderSide, soak);
    }

    /// <summary>Builds the attacking side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildAttackers</c>: named units must be able to fire at the target in a ranged engagement, and assumed ones stand at the target.</para>
    /// <para>When to use: Once per call.</para>
    /// <para>Expected outcome: The side, or its error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The attackers as the model gave them</param>
    /// <param name="field">The field of the call</param>
    private static EstimateSide Attackers(SideArgs raw, BattleEstimateField field)
    {
        if (!raw.Units.IsEmpty)
        {
            return RealAttackers(raw.Units, field);
        }

        if (raw.Assumed.Any(entry => string.Equals(entry.Type, "air", StringComparison.Ordinal)))
        {
            return EstimateSide.Failed(AirRefusal);
        }

        int index = 0;
        ImmutableArray<EstimateUnit> combat = [.. raw.Assumed
            .SelectMany(entry => Enumerable.Range(0, entry.Count).Select(_ => Assumed($"assumed-attacker-{index++.ToString(CultureInfo.InvariantCulture)}", entry.Type, field)))
            .Select(unit => unit with { WeatherPenalty = field.AttackPenalty(unit) })
            .Select(unit => unit with { Cover = field.CoverAgainst(unit) })];
        return new EstimateSide(combat, new JsonArray([.. combat.Select(unit => (JsonNode)new JsonObject { ["unitId"] = unit.Id, ["type"] = unit.TypeName, ["attackValue"] = unit.AttackThreshold() })]), null, false);
    }

    /// <summary>Builds the attacking side from named units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildRealAttackers</c>.</para>
    /// <para>When to use: When the attackers name their units.</para>
    /// <para>Expected outcome: The side, or the first error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The unit ids</param>
    /// <param name="field">The field of the call</param>
    private static EstimateSide RealAttackers(ImmutableArray<string> ids, BattleEstimateField field)
    {
        List<EstimateUnit> combat = [];
        foreach (string id in ids)
        {
            (EstimateUnit? unit, string? error) = field.Find(id);
            if (unit is null)
            {
                return EstimateSide.Failed(error ?? string.Empty);
            }

            if (unit.Type == UnitType.Air)
            {
                return EstimateSide.Failed(AirRefusal);
            }

            combat.Add(unit);
        }

        ImmutableArray<EstimateUnit> usable = [.. (field.Ranged ? combat.Where(unit => field.CanFire(unit.Type, unit.Cell)) : combat)
            .Select(unit => field.WithBonuses(unit, field.Ranged ? unit.Cell : field.Target))
            .Select(unit => unit with { WeatherPenalty = field.AttackPenalty(unit) })
            .Select(unit => unit with { Cover = field.CoverAgainst(unit) })];
        if (usable.IsEmpty)
        {
            EstimateUnit first = combat[0];
            int? distance = HexRange.Distance(first.Cell, field.Target);
            string reach = distance is { } hops ? $"distance {hops}" : "an unmeasurable distance";
            return EstimateSide.Failed($"Attacker {first.Id} ({field.DescribeReach(first.Type, first.Cell)}) cannot reach target hex at {reach} under battle range, terrain, and line-of-sight rules");
        }

        HashSet<string> usableIds = [.. usable.Select(unit => unit.Id)];
        string[] excluded = [.. combat.Where(unit => !usableIds.Contains(unit.Id)).Select(unit => unit.Id)];
        if (excluded.Length > 0)
        {
            field.Warnings.Add($"Excluded out-of-range attackers: {string.Join(", ", excluded)}");
        }

        return new EstimateSide(usable, new JsonArray([.. usable.Select(unit => (JsonNode)AttackerRow(unit, field))]), null, false);
    }

    /// <summary>Builds one attacker row.</summary>
    /// <remarks>
    /// <para>Purpose: The row names the unit, its attack value, its bonuses and its cell.</para>
    /// <para>When to use: For each usable attacker.</para>
    /// <para>Expected outcome: The row in the reference's key order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker</param>
    /// <param name="field">The field of the call</param>
    private static JsonObject AttackerRow(EstimateUnit unit, BattleEstimateField field)
    {
        var row = new JsonObject { ["unitId"] = unit.Id, ["type"] = unit.TypeName, ["attackValue"] = unit.AttackThreshold() };
        EstimateSides.AddBonuses(row, unit);
        row["position"] = field.View.Area.TryCode(unit.Cell);
        return row;
    }

    /// <summary>Builds the defending side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildDefenders</c>: named units are moved to the target, assumed ones are made up, and otherwise the target's units that are not the asking seat's defend.</para>
    /// <para>When to use: Once per call.</para>
    /// <para>Expected outcome: The side, or its error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The defenders as the model gave them, or null</param>
    /// <param name="field">The field of the call</param>
    private static EstimateSide Defenders(SideArgs? raw, BattleEstimateField field)
    {
        if (raw is { Units.IsEmpty: false })
        {
            List<EstimateUnit> named = [];
            foreach (string id in raw.Units)
            {
                (EstimateUnit? unit, string? error) = field.Find(id);
                if (unit is null)
                {
                    return EstimateSide.Failed(error ?? string.Empty);
                }

                named.Add(field.WithBonuses(unit with { Cell = field.Target }, field.Target));
            }

            return EstimateSides.DefenderSide([.. named], false);
        }

        if (raw is { Assumed.IsEmpty: false })
        {
            int index = 0;
            return EstimateSides.DefenderSide([.. raw.Assumed.SelectMany(entry => Enumerable.Range(0, entry.Count).Select(_ => Assumed($"assumed-defender-{index++.ToString(CultureInfo.InvariantCulture)}", entry.Type, field)))], false);
        }

        (ImmutableArray<EstimateUnit> fighting, ImmutableArray<EstimateUnit> sittingOut) = field.UnitsAtTarget();
        ImmutableArray<EstimateUnit> defending = [.. fighting.Where(unit => unit.Owner?.Seat != field.View.Seat).Select(unit => field.WithBonuses(unit, field.Target))];
        string[] excluded = [.. sittingOut.Where(unit => unit.Owner?.Seat != field.View.Seat).Select(unit => unit.Id)];
        if (excluded.Length > 0)
        {
            field.Warnings.Add($"Excluded units that sit out {field.EngagementName} combat: {string.Join(", ", excluded)}");
        }

        return EstimateSides.DefenderSide(defending, true);
    }

    /// <summary>Makes an assumed unit at the target.</summary>
    /// <remarks>
    /// <para>Purpose: An assumed unit has no owner, bonuses or weather tags.</para>
    /// <para>When to use: For assumed attackers and defenders.</para>
    /// <para>Expected outcome: The unit, of the named type or infantry when the type is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The made-up id</param>
    /// <param name="typeName">The type as the model wrote it</param>
    /// <param name="field">The field of the call</param>
    private static EstimateUnit Assumed(string id, string typeName, BattleEstimateField field)
    {
        UnitType? known = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => candidate is { } named && string.Equals(named.ToString().ToLowerInvariant(), typeName, StringComparison.Ordinal));
        return new EstimateUnit(id, typeName, known ?? UnitType.Infantry, null, field.Target, []) { HitsLeft = UnitStrength.MaxHits(field.View.Context.State.Settings, known ?? UnitType.Infantry) };
    }

    /// <summary>Predicts a ranged engagement.</summary>
    /// <remarks>
    /// <para>Purpose: The attackers fire once and the defenders that can fire back do so.</para>
    /// <para>When to use: For a ranged engagement.</para>
    /// <para>Expected outcome: The finished answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far</param>
    /// <param name="field">The field of the call</param>
    /// <param name="sides">The attackers and the defenders</param>
    /// <param name="facts">Whether the attackers are real units, and the soak</param>
    private static JsonObject Ranged(JsonObject answer, BattleEstimateField field, (EstimateSide Attackers, EstimateSide Defenders) sides, (bool Real, int Soak) facts)
    {
        (EstimateSide attackers, EstimateSide defenders) = sides;
        (bool real, int soak) = facts;
        string? details = null;
        ImmutableArray<double> returnChances = [];
        if (real)
        {
            ImmutableArray<HexCell> attackerCells = [.. attackers.Combat.Select(unit => unit.Cell).Distinct()];
            ImmutableArray<EstimateUnit> eligible = [.. defenders.Combat.Where(unit => field.CanReturnFire(unit, attackerCells))];
            int? distance = attackerCells.IsEmpty ? 0 : HexRange.Distance(field.Target, attackerCells[0]);
            string label = distance is { } hops ? ReferenceNumbers.ToText(hops) : "unknown";
            string[] who = [.. eligible.Select(unit => $"{unit.Id} ({unit.TypeName}, {field.DescribeReach(unit.Type, unit.Cell)}) can return fire - attacker at distance {label}{(unit.Type == UnitType.Air ? string.Empty : ", within range")}")];
            details = who.Length > 0 ? string.Join("; ", who) : null;
            returnChances = EngagementOdds.Chances(eligible.Select(unit => (unit with { WeatherPenalty = field.RangedPenalty(unit) }).AttackThreshold()));
        }
        else
        {
            field.Warnings.Add("Using assumed attackers - return fire not evaluated (attacker position unknown)");
        }

        int attackerCount = attackers.Combat.Length;
        EngagementPrediction prediction = EngagementOdds.Predict(EngagementOdds.Chances(attackers.Combat.Select(unit => unit.AttackThreshold())), returnChances, (EstimateCombatTool.Ladder(attackers.Combat, true), EstimateCombatTool.Ladder(defenders.Combat, false)), soak);
        string lead = attackers.Combat.FirstOrDefault()?.TypeName ?? "attacker";
        int leadAttack = attackerCount > 0 ? attackers.Combat[0].AttackThreshold() : 0;
        double percent = ReferenceNumbers.Round(EngagementOdds.HitChance(leadAttack) * 100);
        string fragment = details is not null ? $" {details}." : string.Empty;
        string reasoning = $"{lead} attacks at value {leadAttack} ({ReferenceNumbers.ToText(percent)}% hit chance).{fragment} {EstimateCombatTool.Expected(prediction)}";
        return EstimateCombatTool.Finish(answer, field.Warnings, defenders, details, prediction, reasoning, null);
    }

    /// <summary>Predicts a melee engagement.</summary>
    /// <remarks>
    /// <para>Purpose: Melee roles are random, so the prediction averages both role cases.</para>
    /// <para>When to use: For a melee engagement.</para>
    /// <para>Expected outcome: The finished answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answer">The answer so far</param>
    /// <param name="field">The field of the call</param>
    /// <param name="attackers">The attackers</param>
    /// <param name="defenders">The defenders</param>
    /// <param name="soak">The hits the cell absorbs</param>
    private static JsonObject Melee(JsonObject answer, BattleEstimateField field, EstimateSide attackers, EstimateSide defenders, int soak)
    {
        ImmutableArray<double> attackerAttack = EngagementOdds.Chances(attackers.Combat.Select(unit => unit.AttackThreshold()));
        ImmutableArray<double> attackerDefense = EngagementOdds.Chances(attackers.Combat.Select(unit => unit.DefenseThreshold()));
        ImmutableArray<double> defenderAttack = EngagementOdds.Chances(defenders.Combat.Select(unit => unit.AttackThreshold()));
        ImmutableArray<double> defenderDefense = EngagementOdds.Chances(defenders.Combat.Select(unit => unit.DefenseThreshold()));
        (ImmutableArray<int>, ImmutableArray<int>) ladders = (EstimateCombatTool.Ladder(attackers.Combat, false), EstimateCombatTool.Ladder(defenders.Combat, false));
        EngagementPrediction first = EngagementOdds.Predict(attackerAttack, defenderDefense, ladders, soak);
        EngagementPrediction second = EngagementOdds.Predict(attackerDefense, defenderAttack, ladders, soak);
        EngagementPrediction prediction = EngagementOdds.Average(first, second);
        var roles = new JsonObject { ["attackersRollAttack"] = EstimateCombatTool.Case(first), ["attackersRollDefense"] = EstimateCombatTool.Case(second) };
        string reasoning = "Melee roles are random: half the time the attackers roll attack values and the defenders roll defense values, "
            + $"otherwise the roles swap; this prediction averages both cases. {EstimateCombatTool.Expected(prediction)}";
        return EstimateCombatTool.Finish(answer, field.Warnings, defenders, null, prediction, reasoning, roles);
    }
}
