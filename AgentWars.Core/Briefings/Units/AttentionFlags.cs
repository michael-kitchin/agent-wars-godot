using System.Text.Json.Nodes;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the units' own attention flags.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildAttentionFlags</c>, strategic mode: the threats, the warnings, the orders that recede, the units that can shoot and the units that can take a mission.</para>
/// <para>When to use: Once for each briefing. The production, treasury and campaign bullets are added by the caller.</para>
/// <para>Expected outcome: Up to five threat or warning bullets, then the armed-units bullet, then the mission bullet, or the text <c>None.</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AttentionFlags
{
    /// <summary>The units named in the armed-units bullet.</summary>
    public const int ArmedUnitsListed = 12;

    /// <summary>The bullets of the first kinds that fit with the two reserved ones.</summary>
    private const int BulletLimit = 5;

    /// <summary>The rank of the armed-units bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Threat and warning candidates rank below 4, so the armed-units bullet sorts after them and can be reserved a place.</para>
    /// <para>When to use: By <see cref="Build"/> when it ranks candidates, picks the reserved bullets and cuts the threat bullets.</para>
    /// <para>Expected outcome: The number 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ArmedRank = 4;

    /// <summary>The rank of the mission bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the bullet about orderless units that can take a mission after the armed-units bullet.</para>
    /// <para>When to use: By <see cref="Build"/> when it ranks candidates and picks the reserved bullets.</para>
    /// <para>Expected outcome: The number 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MissionRank = 5;

    /// <summary>One bullet that may be shown, with its rank.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Build"/> sort the bullets by rank and then by text before it cuts them to the limit.</para>
    /// <para>When to use: Made for each threat, the armed-units bullet and the mission bullet.</para>
    /// <para>Expected outcome: An immutable value. A lower rank sorts first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Text">The bullet text without its dash.</param>
    /// <param name="Rank">The sort rank, where the armed-units and mission bullets have the two highest.</param>
    private sealed record Candidate(string Text, int Rank);

    /// <summary>Builds the flags.</summary>
    /// <remarks>
    /// <para>Purpose: Collects candidates for every unit that needs action, sorts them by rank and then by text, and keeps the reserved bullets.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The bullets joined by line feeds, or <c>None.</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessments">The unit assessments.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    /// <param name="orderless">The orderless units that can take a mission, or null.</param>
    /// <param name="airStrikeRowUnitIds">The units with an air-strike row.</param>
    /// <param name="held">The units held by an operation.</param>
    /// <param name="battle">Whether the flags are for a tactical battle, where only a ranged or air-strike shot counts as an orderable one.</param>
    public static string Build(IReadOnlyList<UnitAssessment> assessments, bool standingOrdersActive, OrderlessAction? orderless, IReadOnlySet<string> airStrikeRowUnitIds, IReadOnlySet<string> held, bool battle = false)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        List<Candidate> candidates = [];
        List<string> armed = [];
        foreach (UnitAssessment a in assessments.Where(a => UnitRules.NeedsAction(a, standingOrdersActive, !battle, airStrikeRowUnitIds)))
        {
            if (HasOrderableShot(a, battle) || UnitRules.HasListedAirStrike(a, airStrikeRowUnitIds))
            {
                armed.Add(a.UnitId);
            }

            if (!held.Contains(a.UnitId) && Threat(a, standingOrdersActive) is { } candidate)
            {
                candidates.Add(candidate);
            }
        }

        if (armed.Count > 0)
        {
            Dictionary<string, UnitAssessment> byId = assessments.ToDictionary(a => a.UnitId, StringComparer.Ordinal);
            string[] listed = [.. armed.Take(ArmedUnitsListed)];
            bool air = armed.Any(id => byId.GetValueOrDefault(id)?.Type == "air");
            candidates.Add(new Candidate(ArmedUnitsText.Bullet(listed, armed.Count - listed.Length, byId, air, battle), ArmedRank));
        }

        int missions = orderless?.MissionCount(assessments, held) ?? 0;
        if (missions > 0)
        {
            candidates.Add(new Candidate(OrderlessAction.AttentionText(missions), MissionRank));
        }

        if (candidates.Count == 0)
        {
            return "None.";
        }

        List<Candidate> sorted = [.. candidates.OrderBy(c => c.Rank).ThenBy(c => c.Text, ReferenceOrder.Comparer)];
        Candidate? armedBullet = sorted.FirstOrDefault(c => c.Rank == ArmedRank);
        Candidate? missionBullet = sorted.FirstOrDefault(c => c.Rank == MissionRank);
        int reserved = (armedBullet is null ? 0 : 1) + (missionBullet is null ? 0 : 1);
        List<Candidate> selected = [.. sorted.Where(c => c.Rank < ArmedRank).Take(BulletLimit - reserved)];
        selected.AddRange(new[] { armedBullet, missionBullet }.OfType<Candidate>());
        return string.Join('\n', selected.Select(c => $"- {c.Text}"));
    }

    /// <summary>Reports whether the unit has a shot that can be ordered.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>hasOrderableShotThisTurn</c> for the strategic map: infantry has no ranged attack to order.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: True for a legal attack on a unit that is not infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    /// <param name="battle">Whether the shot is for a tactical battle, where only a ranged or air strike can be ordered.</param>
    private static bool HasOrderableShot(UnitAssessment a, bool battle = false) =>
        battle ? a.AttackTypes.Any(type => type is "ranged" or "air_strike") : a.AttackTypes.Count > 0 && a.Type != "infantry";

    /// <summary>Picks the threat or warning candidate of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Without standing orders only critical and moderate threats count. With them, a unit that can close, has no order, has a warning order or has a receding order gets its own sentence.</para>
    /// <para>When to use: By <see cref="Build"/> for each unit that needs action and is not held.</para>
    /// <para>Expected outcome: The candidate, or null when the unit has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The unit's assessment.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    private static Candidate? Threat(UnitAssessment a, bool standingOrdersActive)
    {
        string? severity = a.Severities.Contains("critical") ? "critical" : a.Severities.Contains("moderate") ? "moderate" : a.Severities.Contains("low") ? "low" : null;
        int rank = severity switch { "critical" => 0, "moderate" => 1, "low" => 2, _ => 3 };
        JsonObject? nearest = a.NearestEnemy;
        string enemy = UnitAssessment.Text(nearest, "unitId") ?? string.Empty;
        string distance = ReferenceNumbers.ToText(UnitAssessment.Number(nearest, "hexDistance") ?? 0);
        bool actionable = UnitRules.HasActionableThreat(a);
        if (!standingOrdersActive)
        {
            return severity is "critical" or "moderate" && nearest is not null ? new Candidate($"{a.UnitId} faces a {severity} threat (nearest enemy: {enemy}, distance {distance}).", rank) : null;
        }

        if (UnitRules.CanCloseThisTurn(a, true) && actionable && nearest is not null && !HasOrderableShot(a))
        {
            return new Candidate($"{a.UnitId} faces a {severity} threat (nearest enemy: {enemy}, distance {distance}).", rank);
        }

        if (a.Order is null && actionable && nearest is not null)
        {
            return new Candidate($"{a.UnitId} has no standing order and faces a {severity ?? "moderate"} threat (nearest enemy: {enemy}, distance {distance}).", rank);
        }

        if (UnitAssessment.Text(a.Order, "status") is { Length: > 0 } status && UnitRules.WarningStatuses.Contains(status))
        {
            return new Candidate($"{a.UnitId} standing order is in warning state ({status}) — decide follow-on orders.", 2);
        }

        return StandingMarchReceding.Recedes(a) && actionable && nearest is not null && !HasOrderableShot(a)
            ? new Candidate(StandingMarchReceding.AttentionText(a.UnitId, enemy, StandingMarchReceding.OrderType(a.Order)), 1)
            : null;
    }
}
