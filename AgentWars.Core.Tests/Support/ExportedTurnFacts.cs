using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the facts of the last turn from an exported match, for the tests that evaluate consultation events.</summary>
/// <remarks>
/// <para>Purpose: The event rules read what happened in the turn before a consultation (who fought, what was removed or destroyed, who marched). The export keeps those facts on its turn steps, with seat names and unit ids as text.</para>
/// <para>When to use: By the replay and event tests that need the facts that precede an exported consultation.</para>
/// <para>Expected outcome: Turn facts with the seats mapped by position in the names, or null for the first turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ExportedTurnFacts
{
    /// <summary>Finds the facts row of the last turn step before a consultation step.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation follows the turn step whose facts it reacts to.</para>
    /// <para>When to use: Once for each consultation that is replayed after the first turn.</para>
    /// <para>Expected outcome: The facts row, or null when no turn step precedes the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    /// <param name="consultation">The consultation step.</param>
    public static JsonElement? RowBefore(ExportedAiMatch match, ExportedAiStep consultation)
    {
        JsonElement? last = null;
        foreach (ExportedAiStep step in match.Steps)
        {
            if (ReferenceEquals(step, consultation))
            {
                return last;
            }

            if (step.Kind == "turn")
            {
                last = step.Json.GetProperty("facts");
            }
        }

        return last;
    }

    /// <summary>Builds the facts of the previous turn from the facts row of an exported turn step.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the exported row into the port's own facts value.</para>
    /// <para>When to use: Once for each exported consultation after the first turn.</para>
    /// <para>Expected outcome: Turn facts with the seat names mapped to seat ids by their position in the names. The table of seats that observed an enemy is left empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state that gives the seat ids.</param>
    /// <param name="names">The reference's seat names in the order of the seats.</param>
    /// <param name="facts">The exported facts row.</param>
    public static TurnFacts Of(MatchState state, string[] names, JsonElement facts)
    {
        ImmutableDictionary<SeatId, ImmutableArray<UnitId>> Table(string property) => facts.GetProperty(property).EnumerateObject()
            .ToImmutableDictionary(row => state.Seats[Array.IndexOf(names, row.Name)].Id, row => row.Value.EnumerateArray().Select(id => UnitId.TryParse(id.GetString() ?? string.Empty)!.Value).ToImmutableArray());
        return new TurnFacts(
            Table("combatants"),
            [.. facts.GetProperty("removed").EnumerateArray().Select(id => UnitId.TryParse(id.GetString() ?? string.Empty)!.Value)],
            Table("removedBySeat"),
            [.. facts.GetProperty("destroyed").EnumerateArray().Select(row => new AgentWars.Core.Losses.InfrastructureEvent(AiStates.Cell(row, "h3Index"), RecordedOrderSets.TargetOf(AiStates.Text(row, "targetType")), row.GetProperty("changedRubbleCount").GetInt32(), row.GetProperty("destroyedAirUnitsCount").GetInt32()))],
            facts.GetProperty("marched").EnumerateObject().ToImmutableDictionary(row => state.Seats[Array.IndexOf(names, row.Name)].Id, row => row.Value.GetBoolean()),
            ImmutableDictionary<SeatId, bool>.Empty);
    }
}
