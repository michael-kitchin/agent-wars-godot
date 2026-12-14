using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Operations;

/// <summary>Writes what an air unit carries.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>infantryAboardLabel</c>.</para>
/// <para>When to use: By the Air Operations Status table.</para>
/// <para>Expected outcome: The infantry units aboard in code unit order, or the word none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AirCargoLabel
{
    /// <summary>Lists the infantry aboard an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts the IDs the way JavaScript's code unit comparison does.</para>
    /// <para>When to use: By the Air Operations Status table.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="air">The air unit's ID.</param>
    public static string AirLabel(MatchState state, UnitId air)
    {
        string[] aboard = [.. state.Units.Where(unit => unit.Type == UnitType.Infantry && unit.Carrier == air).Select(unit => Storage.StoredText.Of(unit.Id)).Order(StringComparer.Ordinal)];
        return aboard.Length > 0 ? string.Join(", ", aboard) : "none";
    }
}
