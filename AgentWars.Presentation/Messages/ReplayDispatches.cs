using System.Collections.Immutable;

namespace AgentWars.Presentation.Messages;

/// <summary>Picks the commanders' words that a replay step shows.</summary>
/// <remarks>
/// <para>Purpose: A step of the replay of a match played here opens the message window with what the commanders said then, as the reference does. The host's replay steps hold no messages, so the words come from the store that the client already filled with every line sent to its seat. Nothing is marked read.</para>
/// <para>When to use: By the replay, when a turn step or a beat step lands.</para>
/// <para>Expected outcome: Dispatches with words in the order of the store. A step shows only what the seat already received.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayDispatches
{
    /// <summary>Picks the dispatches of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: A turn step shows the broadcasts, strategy notes and messages of its turn, and none of a battle's.</para>
    /// <para>When to use: When a turn step lands.</para>
    /// <para>Expected outcome: The turn's dispatches that have prose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="all">Every dispatch in the store.</param>
    /// <param name="turn">The turn that the step shows.</param>
    public static ImmutableArray<CommanderDispatch> ForTurn(IEnumerable<CommanderDispatch> all, int turn)
    {
        ArgumentNullException.ThrowIfNull(all);
        return [.. all.Where(dispatch => !dispatch.InBattle && dispatch.Turn == turn && dispatch.HasProse)];
    }

    /// <summary>Picks the dispatches of one beat of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A beat step shows the lines written in that battle at its own beat, as a turn step shows the lines of its own turn and as the reference does.</para>
    /// <para>When to use: When a beat step lands.</para>
    /// <para>Expected outcome: The battle's dispatches for that beat that have prose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="all">Every dispatch in the store.</param>
    /// <param name="battle">The battle's ID.</param>
    /// <param name="beat">The beat of the step.</param>
    public static ImmutableArray<CommanderDispatch> ForBeat(IEnumerable<CommanderDispatch> all, string battle, int beat)
    {
        ArgumentNullException.ThrowIfNull(all);
        return [.. all.Where(dispatch => dispatch.InBattle && dispatch.HasProse && string.Equals(dispatch.BattleId, battle, StringComparison.Ordinal) && dispatch.Beat == beat)];
    }
}
