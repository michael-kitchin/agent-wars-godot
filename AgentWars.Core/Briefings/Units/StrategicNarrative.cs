using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Writes the opening paragraph of the commander's briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>strategicNarrative.ts</c>: the unit count, the observed enemies, how many units are in contact, have no order or face a critical threat, and what to do next.</para>
/// <para>When to use: Once for each briefing, under its title.</para>
/// <para>Expected outcome: Up to five sentences on one line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StrategicNarrative
{
    /// <summary>The most sentences the paragraph holds.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the narrative to a short paragraph even when every optional sentence applies.</para>
    /// <para>When to use: By <see cref="Build"/> when it joins the sentences.</para>
    /// <para>Expected outcome: The paragraph keeps its first five sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SentenceLimit = 5;

    /// <summary>Writes the paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the seat's units and the other sides' units in the seat's view, then the assessments that matter.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The paragraph text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="assessments">The unit assessments.</param>
    /// <param name="standingOrdersActive">Whether standing orders are on.</param>
    /// <param name="held">The units held by an operation.</param>
    public static string Build(CommanderView view, IReadOnlyList<UnitAssessment> assessments, bool standingOrdersActive, IReadOnlySet<string> held)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(assessments);
        Owner own = Owner.Of(view.Seat);
        MatchUnit[] mine = [.. view.Units.Where(unit => unit.Owner == own)];
        int observed = view.Units.Count(unit => unit.Owner != own);
        int inContact = assessments.Count(a => a.Severities.Count > 0 && a.Result["nearbyEnemies"] is JsonArray rows
            && rows.Any(row => row is JsonObject enemy && (Flag(enemy, "inRangedRange") || Flag(enemy, "inMeleeRange"))));
        int noOrder = standingOrdersActive ? assessments.Count(a => a.Order is null && !held.Contains(a.UnitId)) : 0;
        int critical = assessments.Count(a => !held.Contains(a.UnitId) && a.Severities.Contains("critical") && (!standingOrdersActive || UnitRules.NeedsAction(a, true, true, EmptyIds)));
        string count = $"Turn {view.State.TurnNumber}: you command {mine.Length} unit(s); currently observed enemy units: {observed}.";
        List<string> sentences = [mine.Length > 0 && observed == 0 ? $"{count} Enemy forces may still be out of view, so scout and preserve contact." : count];
        if (mine.Length == 0)
        {
            sentences.Add("You have no units in play. You are still in the match, so set production on the cities you still hold.");
        }

        if (inContact > 0)
        {
            sentences.Add($"{inContact} of your units are in or near direct combat range.");
        }

        if (noOrder > 0)
        {
            sentences.Add($"{noOrder} unit(s) have no standing order and may need orders this turn.");
        }

        if (critical > 0)
        {
            sentences.Add($"{critical} unit(s) face a critical threat and require immediate attention.");
        }

        sentences.Add(mine.Any(unit => unit.Type == UnitType.Air)
            ? "Review the unit status table, attention flags, and operational map below, then issue movement, ranged attacks, and air strikes as permitted this turn."
            : "Review the unit status table, attention flags, and operational map below, then issue movement and ranged attacks as permitted this turn.");
        return string.Join(' ', sentences.Take(SentenceLimit));
    }

    /// <summary>An empty set of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: The critical threat count asks whether a unit needs action and passes no air strike rows, because the narrative has none.</para>
    /// <para>When to use: By <see cref="Build"/> as the air strike row IDs of that check.</para>
    /// <para>Expected outcome: A set with no members, compared by ordinal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlySet<string> EmptyIds = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>Reads a true flag of an object.</summary>
    /// <remarks>
    /// <para>Purpose: A missing or false flag counts as false.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: True only for a JSON true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="name">The field name.</param>
    private static bool Flag(JsonObject row, string name) =>
        row[name] is JsonValue value && value.GetValueKind() == JsonValueKind.True;
}
