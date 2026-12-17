using System.Text.Json.Nodes;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>Writes the Odds cell of Best Options for a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>bindBestOptionsOdds</c> for a battle: a ranged or move/melee row asks the battle's estimate for its units against its target, and other actions have no odds.</para>
/// <para>When to use: Once for each battle briefing, so that its cache serves every row.</para>
/// <para>Expected outcome: The odds text of each row, or a dash where no fight can be estimated.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleOdds
{
    /// <summary>The seat's view of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The estimate reads the battle from it.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The view given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly BattleView _view;

    /// <summary>The cells already estimated.</summary>
    /// <remarks>
    /// <para>Purpose: Rows that share units and target are estimated once.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The odds text by engagement, units and target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    /// <summary>Starts the odds of one briefing.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the view and an empty cache.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: A resolver.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    public BattleOdds(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        _view = view;
    }

    /// <summary>Writes the odds of one row.</summary>
    /// <remarks>
    /// <para>Purpose: Calls the battle's estimate with the row's units, in ordinal order, and formats its prediction.</para>
    /// <para>When to use: As the odds callback of the table.</para>
    /// <para>Expected outcome: <c>Kill: n%, Hurt: n%, Loss: n%</c>, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The row's action word.</param>
    /// <param name="unitIds">The units that take part.</param>
    /// <param name="target">The target cell.</param>
    public string Resolve(string action, IEnumerable<string> unitIds, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(unitIds);
        if (action is not ("ranged" or "move/melee"))
        {
            return BestOptionsOdds.Empty;
        }

        string engagement = action == "ranged" ? "ranged" : "melee";
        string[] ids = [.. unitIds.Order(StringComparer.Ordinal)];
        string key = $"{engagement}\0{string.Join(',', ids)}\0{target}";
        if (_cache.TryGetValue(key, out string? cached))
        {
            return cached;
        }

        GameLog.Trace("Estimating the odds of {0} on {1} in a battle", action, target);
        JsonObject arguments = new()
        {
            ["engagementType"] = engagement,
            ["attackers"] = new JsonObject { ["units"] = new JsonArray([.. ids.Select(id => (JsonNode)id)]) },
            ["targetHex"] = _view.Area.TryCode(target),
        };
        JsonObject answer = BattleEstimateTool.Run(arguments, _view);
        string cell = answer["status"]?.GetValue<string>() == "ok" ? BestOptionsOdds.Format(answer["prediction"]) : BestOptionsOdds.Empty;
        _cache[key] = cell;
        return cell;
    }
}
