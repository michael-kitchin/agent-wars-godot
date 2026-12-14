using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Text;

namespace AgentWars.Core.CommanderTools;

/// <summary>The rounded odds of a prediction.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RangedTargetOdds</c>: chances in whole percent, or null when the estimate has no odds.</para>
/// <para>When to use: By the Odds column and by the preview of a ranged target.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="KillPercent">The chance that every defender falls.</param>
/// <param name="LossPercent">The chance that an attacker is lost.</param>
/// <param name="HurtPercent">The chance of at least one hit.</param>
/// <param name="CountedDefenderIds">The defenders the estimate counted.</param>
public sealed record RangedTargetOdds(int? KillPercent, int? LossPercent, int? HurtPercent, ImmutableArray<string> CountedDefenderIds);

/// <summary>The Odds column of the best options, and the odds preview of a ranged target.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>bestOptionsOdds.ts</c> and <c>rangedTargetOdds.ts</c>. Each row asks the combat estimate for the odds of its action.</para>
/// <para>When to use: By the briefing's Best Options table, and by a client that previews ranged fire.</para>
/// <para>Expected outcome: Text such as <c>Kill: 50%, Hurt: 50%, Loss: 0%</c>, or a dash.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BestOptionsOdds
{
    /// <summary>The text of a row with no odds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>bestOptionsOddsEmpty</c>.</para>
    /// <para>When to use: Compare a cell with it.</para>
    /// <para>Expected outcome: An em dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Empty = "—";

    /// <summary>The consultation's workspace that the combat estimate reads.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each estimate the state, map and briefing hex codes of the seat's own view.</para>
    /// <para>When to use: Set once by the constructor, read by <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The same workspace for the life of the object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConsultWorkspace _workspace;

    /// <summary>The cell text already worked out, by engagement, unit IDs and target.</summary>
    /// <remarks>
    /// <para>Purpose: Rows with the same units and target are estimated once.</para>
    /// <para>When to use: Looked up before and filled after each estimate in <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: One entry for each distinct engagement, unit set and target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    /// <summary>Starts the odds of one briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a cache, so rows with the same units and target are estimated once.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: An object that answers rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public BestOptionsOdds(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        _workspace = workspace;
    }

    /// <summary>Writes the odds of a prediction as text.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBestOptionsOdds</c>. An uncontested prediction, or one that lacks a chance, has no odds.</para>
    /// <para>When to use: For the prediction object of an estimate answer.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prediction">The prediction object, or null.</param>
    public static string Format(JsonNode? prediction)
    {
        if (Percents(prediction) is not { } odds)
        {
            return Empty;
        }

        return $"Kill: {odds.Kill}%, Hurt: {odds.Hurt}%, Loss: {odds.Loss}%";
    }

    /// <summary>Gives the odds of a best-options row.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveBestOptionsOdds</c>. Only ranged fire and move-or-melee rows have odds.</para>
    /// <para>When to use: For each row of the table.</para>
    /// <para>Expected outcome: The text of the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The row's action, such as <c>ranged</c> or <c>move/melee</c>.</param>
    /// <param name="unitIds">The units of the row.</param>
    /// <param name="target">The target hex.</param>
    public string Resolve(string action, IEnumerable<string> unitIds, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(unitIds);
        if (action is not ("ranged" or "move/melee"))
        {
            return Empty;
        }

        string engagement = action == "ranged" ? "ranged" : "melee";
        string[] ids = [.. unitIds.Order(StringComparer.Ordinal)];
        string key = $"{engagement}\0{string.Join(',', ids)}\0{target}";
        if (_cache.TryGetValue(key, out string? cached))
        {
            return cached;
        }

        GameLog.Trace("Estimating the odds of {0} on {1}", action, target);
        JsonObject arguments = new()
        {
            ["engagementType"] = engagement,
            ["attackers"] = new JsonObject { ["units"] = new JsonArray([.. ids.Select(id => (JsonNode)id)]) },
            ["targetHex"] = _workspace.View.Codes.Code(target),
        };
        JsonObject answer = EstimateCombatTool.Run(arguments, _workspace);
        string cell = answer["status"]?.GetValue<string>() == "ok" ? Format(answer["prediction"]) : Empty;
        _cache[key] = cell;
        return cell;
    }

    /// <summary>Previews the odds of ranged fire at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>previewRangedTargetOdds</c>. It counts the defenders that the seat can see and estimates the fire against them.</para>
    /// <para>When to use: By a client that previews a ranged order.</para>
    /// <para>Expected outcome: The odds, or null when no defender is counted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The workspace of the seat.</param>
    /// <param name="attackerIds">The firing units.</param>
    /// <param name="defenderIds">The units at the target.</param>
    /// <param name="target">The target hex.</param>
    public static RangedTargetOdds? Preview(ConsultWorkspace workspace, IEnumerable<string> attackerIds, IEnumerable<string> defenderIds, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(attackerIds);
        ArgumentNullException.ThrowIfNull(defenderIds);
        var field = new EstimateField(workspace, true, target);
        ImmutableArray<string> counted = [.. defenderIds.Where(id => field.Find(id).Unit is not null)];
        if (counted.IsEmpty)
        {
            return null;
        }

        JsonObject arguments = new()
        {
            ["engagementType"] = "ranged",
            ["attackers"] = new JsonObject { ["units"] = new JsonArray([.. attackerIds.Select(id => (JsonNode)id)]) },
            ["defenders"] = new JsonObject { ["units"] = new JsonArray([.. counted.Select(id => (JsonNode)id)]) },
            ["targetHex"] = workspace.View.Codes.Code(target),
        };
        JsonObject answer = EstimateCombatTool.Run(arguments, workspace);
        if (answer["status"]?.GetValue<string>() != "ok" || Percents(answer["prediction"]) is not { } odds)
        {
            return new RangedTargetOdds(null, null, null, counted);
        }

        return new RangedTargetOdds(odds.Kill, odds.Loss, odds.Hurt, counted);
    }

    /// <summary>Rounds the three chances of a prediction to whole percent.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="Format"/> and <see cref="Preview"/>.</para>
    /// <para>When to use: For a prediction object.</para>
    /// <para>Expected outcome: The percents, or null when the prediction is missing, uncontested or lacks a finite chance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="prediction">The prediction object, or null.</param>
    private static (int Kill, int Hurt, int Loss)? Percents(JsonNode? prediction)
    {
        if (prediction is not JsonObject fields || string.Equals(fields["assessment"]?.ToString(), "uncontested", StringComparison.Ordinal))
        {
            return null;
        }

        double? kill = Chance(fields["probabilityDefenderEliminated"]);
        double? hurt = Chance(fields["probabilityAtLeastOneHit"]);
        double? loss = Chance(fields["probabilityAttackerLosesUnit"]);
        return kill is { } k && hurt is { } h && loss is { } l ? ((int)ReferenceNumbers.Round(k * 100), (int)ReferenceNumbers.Round(h * 100), (int)ReferenceNumbers.Round(l * 100)) : null;
    }

    /// <summary>Reads a finite chance from a node.</summary>
    /// <remarks>
    /// <para>Purpose: Only a finite JSON number counts.</para>
    /// <para>When to use: By <see cref="Percents"/>.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    private static double? Chance(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out double number) && double.IsFinite(number) ? number : null;
}
