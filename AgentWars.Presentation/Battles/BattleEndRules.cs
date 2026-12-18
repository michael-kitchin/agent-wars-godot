using AgentWars.Core.Battles;

namespace AgentWars.Presentation.Battles;

/// <summary>Decides how a battle is left after it has ended.</summary>
/// <remarks>
/// <para>Purpose: The checkbox that starts the next turn by itself also shortens the notice, as in the reference.</para>
/// <para>When to use: When the last playback of the battle has ended.</para>
/// <para>Expected outcome: <see cref="BattleEndStep"/> by the reason, the checkbox and whether this client left.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleEndRules
{
    /// <summary>How long a timed notice shows, in milliseconds.</summary>
    public const int TimedNoticeMs = 3000;

    /// <summary>Gives what to do at the end of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A limit, exit or quiet end shows a timed notice with the checkbox on, a decisive end leaves at once, and a null reason leaves at once unless this client sent the exit.</para>
    /// <para>When to use: Once, when the battle has ended.</para>
    /// <para>Expected outcome: With the checkbox off, every notice waits for Ok, except a null reason that this client did not cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason of the notice, or null.</param>
    /// <param name="autoStart">Whether the checkbox that starts the next turn is on.</param>
    /// <param name="leftByThisClient">Whether this client sent Exit Battle.</param>
    public static BattleEndStep For(BattleEndReason? reason, bool autoStart, bool leftByThisClient) => reason switch
    {
        BattleEndReason.BeatLimit or BattleEndReason.Exit or BattleEndReason.Quiet => autoStart ? BattleEndStep.TimedNotice : BattleEndStep.WaitForOk,
        BattleEndReason.Elimination or BattleEndReason.Mutual or BattleEndReason.Idle => autoStart ? BattleEndStep.LeaveNow : BattleEndStep.WaitForOk,
        _ when leftByThisClient => autoStart ? BattleEndStep.LeaveNow : BattleEndStep.WaitForOk,
        _ => BattleEndStep.LeaveNow,
    };
}
