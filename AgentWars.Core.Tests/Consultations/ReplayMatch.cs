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
    /// <param name="withBattles">True for a match that has battles in it, which opens its state from the battle match's own settings.</param>
    public static ReplayMatch Of(ExportedAiMatch match, bool withBattles = false)
    {
        (GameMap map, MatchState start) = withBattles ? BattleMatch.BattleMatchStateTests.Open(match) : AiStates.Start(match);
        return new ReplayMatch(match.Name, map, start, AiStates.NamesOf(match), match) { WithBattles = withBattles };
    }

    /// <summary>Gets whether the match has battles in it, whose tables also describe an open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the reader of the tables before a step.</para>
    /// <para>When to use: Set by <see cref="Of"/>.</para>
    /// <para>Expected outcome: False for the earlier exports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WithBattles { get; init; }

    /// <summary>Builds the state that a set of exported tables describes.</summary>
    /// <remarks>
    /// <para>Purpose: One place that reads the tables of either kind of export.</para>
    /// <para>When to use: By the replay tests, for the tables before or after a step.</para>
    /// <para>Expected outcome: The state, with its open battle when the match has battles.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="tables">The exported tables.</param>
    public MatchState StateOf(AiTables tables) => WithBattles ? BattleMatch.BattleMatchStates.Build(Map, Start, Match, tables) : AiStates.Build(Map, Start, Names, tables);
}
