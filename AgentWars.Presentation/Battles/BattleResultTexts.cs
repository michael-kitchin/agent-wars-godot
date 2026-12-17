using AgentWars.Core.Battles;

namespace AgentWars.Presentation.Battles;

/// <summary>The sentence that tells how a battle ended.</summary>
/// <remarks>
/// <para>Purpose: The result notice of an AI-only battle names the winner from the host's notice and never from the units on screen, because fog may hide some. A Neutral winner is named like any other.</para>
/// <para>When to use: When a battle's ending notice arrives.</para>
/// <para>Expected outcome: A sentence, or null when the battle closes without a notice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleResultTexts
{
    /// <summary>The sentence of a battle that this client left.</summary>
    public const string LeftSentence = "The battle was left.";

    /// <summary>Gives the sentence of an ending.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the end reason to the reference's words.</para>
    /// <para>When to use: Once, when the battle ends.</para>
    /// <para>Expected outcome: A null reason gives <see cref="LeftSentence"/> only after this client's own exit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason of the notice, or null.</param>
    /// <param name="winnerName">The display name of the notice's winner, or null.</param>
    /// <param name="beats">The beats completed, which is one fewer than the beat that the last view names to be played next.</param>
    /// <param name="leftByThisClient">Whether this client sent Exit Battle.</param>
    public static string? Of(BattleEndReason? reason, string? winnerName, int beats, bool leftByThisClient) => reason switch
    {
        BattleEndReason.Elimination when winnerName is { Length: > 0 } => $"{winnerName} wins the battle.",
        BattleEndReason.Elimination or BattleEndReason.Mutual => "All units destroyed.",
        BattleEndReason.Exit => AiOnlyBeatLimit.ExitSentence(),
        BattleEndReason.Quiet => AiOnlyBeatLimit.QuietSentence(AgentWars.Core.Battles.Beats.QuietBeats.ToEnd),
        BattleEndReason.Idle => "The battle ended with no orders left to carry out.",
        BattleEndReason.BeatLimit => AiOnlyBeatLimit.LimitSentence(beats),
        null when leftByThisClient => LeftSentence,
        _ => null,
    };
}
