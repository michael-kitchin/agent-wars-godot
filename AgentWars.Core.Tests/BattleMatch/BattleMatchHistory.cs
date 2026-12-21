using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Tests.Turns;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Plays the turns of an exported match once, in order, and keeps what the tables of a step cannot say.</summary>
/// <remarks>
/// <para>Purpose: The reference keeps each unit's previous hex in the memory of its process and not in a table, and a battle's placement and the probe that offers it depend on it. The previous hexes are therefore carried from one turn to the next by the port's own turns, whose placement draws then prove them.</para>
/// <para>When to use: By the tests of the turns and battles of the exported matches with battles.</para>
/// <para>Expected outcome: For each step, the previous hexes that held before it, and for each turn step the outcome of playing it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleMatchHistory
{
    /// <summary>One turn step played from its own tables.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the turn test compares and what the battle tests start from.</para>
    /// <para>When to use: Read from <see cref="Of"/>.</para>
    /// <para>Expected outcome: The differences found, the turn's result and the state it started from.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Differences">The differences from the reference.</param>
    /// <param name="Result">The port's result.</param>
    /// <param name="Before">The state the turn started from.</param>
    public sealed record PlayedTurn(List<string> Differences, TurnResult Result, MatchState Before);

    /// <summary>The walk of one match.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs each step with the previous hexes before it.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Arrays as long as the match's steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Previous">The previous hexes before each step.</param>
    /// <param name="Turns">The played turn of each turn step, null for the others.</param>
    public sealed record Walk(ImmutableArray<ImmutableSortedDictionary<UnitId, HexCell>> Previous, ImmutableArray<PlayedTurn?> Turns);

    private static readonly ConcurrentDictionary<string, Lazy<Walk>> Walks = new(StringComparer.Ordinal);

    /// <summary>Gives the walk of a match, playing its turns the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Plays each match's turns once for all the tests.</para>
    /// <para>When to use: By the tests of the turns and battles.</para>
    /// <para>Expected outcome: The walk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The match's name.</param>
    public static Walk Of(string name) => Walks.GetOrAdd(name, key => new Lazy<Walk>(() => Play(key))).Value;

    private static Walk Play(string name)
    {
        ExportedAiMatch match = ExportedBattleMatch.Match(name);
        (GameMap map, MatchState start) = BattleMatchStateTests.Open(match);
        string[] names = AiStates.NamesOf(match);
        ImmutableSortedDictionary<UnitId, HexCell> previous = ImmutableSortedDictionary<UnitId, HexCell>.Empty;
        ImmutableArray<ImmutableSortedDictionary<UnitId, HexCell>>.Builder before = ImmutableArray.CreateBuilder<ImmutableSortedDictionary<UnitId, HexCell>>();
        ImmutableArray<PlayedTurn?>.Builder turns = ImmutableArray.CreateBuilder<PlayedTurn?>();
        for (int index = 0; index < match.Steps.Length; index++)
        {
            before.Add(previous);
            ExportedAiStep step = match.Steps[index];
            if (step.Kind != "turn")
            {
                turns.Add(null);
                continue;
            }

            (List<string> differences, TurnResult result, MatchState state) = ExportedAiTurnTests.Play(map, start with { PreviousHexes = previous }, names, step, match.Steps[index - 1], true);
            turns.Add(new PlayedTurn(differences, result, state));
            previous = result.State.PreviousHexes;
        }

        return new Walk(before.ToImmutable(), turns.ToImmutable());
    }
}
