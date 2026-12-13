using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the result of an ended match.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>game_over</c> (<c>1</c>), <c>winner</c> (empty for none) and <c>game_end_reason</c>, only when the match has ended.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>. On read it sets the phase to ended, because the turn state of an ended match says <c>planning</c>.</para>
/// <para>Expected outcome: An ended match comes back ended, with its result.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unreadable key.</para>
/// </remarks>
internal sealed class ResultConfig : IConfigGroup
{
    /// <summary>Lists the keys of the result.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the result.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: Three keys for an ended match, none otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Result is not { } result)
        {
            yield break;
        }

        yield return new("game_over", "1");
        yield return new("winner", result.Winner is { } winner ? StoredText.Of(winner) : string.Empty);
        yield return new("game_end_reason", StoredText.Of(result.Reason));
    }

    /// <summary>Reads the result into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the result and the ended phase.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state, ended when <c>game_over</c> is there.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.ContainsKey("game_over"))
        {
            return state;
        }

        string winner = ConfigValues.Require(values, "winner");
        var result = new MatchResult(StoredText.ParseEndReason(ConfigValues.Require(values, "game_end_reason")), winner.Length == 0 ? null : StoredText.ParseSeat(winner));
        return state with { Phase = MatchPhase.Ended, Result = result };
    }
}
