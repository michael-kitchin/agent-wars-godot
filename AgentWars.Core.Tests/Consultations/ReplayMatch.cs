using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>An exported match with what a replay of its consultations needs to rebuild each state.</summary>
/// <remarks>
/// <para>Purpose: Bundles the name, the map, the opening state, the reference's seat names and the match itself, so a replay takes one argument for the match and can look up the turn facts that precede a consultation.</para>
/// <para>When to use: By the replay tests, once for each exported match.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The name of the match.</param>
/// <param name="Map">The map.</param>
/// <param name="Start">The state at the start of the match.</param>
/// <param name="Names">The reference's seat names in the order of the seats.</param>
/// <param name="Match">The exported match.</param>
internal sealed record ReplayMatch(string Name, GameMap Map, MatchState Start, string[] Names, ExportedAiMatch Match)
{
    /// <summary>Loads an exported match for a replay.</summary>
    /// <remarks>
    /// <para>Purpose: One place that builds the map, the opening state and the seat names of an export.</para>
    /// <para>When to use: Once for each exported match.</para>
    /// <para>Expected outcome: The bundle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The exported match.</param>
    public static ReplayMatch Of(ExportedAiMatch match)
    {
        (GameMap map, MatchState start) = AiStates.Start(match);
        return new ReplayMatch(match.Name, map, start, AiStates.NamesOf(match), match);
    }
}
