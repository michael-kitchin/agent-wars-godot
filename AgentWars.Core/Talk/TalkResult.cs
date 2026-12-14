namespace AgentWars.Core.Talk;

/// <summary>Why a commander said nothing in a talk.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkSilenceReason</c> of the reference.</para>
/// <para>When to use: In a silent talk result.</para>
/// <para>Expected outcome: One of the six reasons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TalkSilence
{
    /// <summary>The commander does not talk in this match.</summary>
    Abstained,

    /// <summary>The call or the prompt failed.</summary>
    Failed,

    /// <summary>The call used up its time.</summary>
    TimedOut,

    /// <summary>The reply held no usable object.</summary>
    Unparsed,

    /// <summary>The caller stopped the talk.</summary>
    Cancelled,

    /// <summary>The commander had no one to write to.</summary>
    NoRecipients,
}

/// <summary>What one talk gave.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkSeatResult</c> of the reference: the reply that was read, or the reason for silence, with the cost of the call.</para>
/// <para>When to use: As the result of a talk request and an entry of a talk round.</para>
/// <para>Expected outcome: Exactly one of <see cref="Reply"/> and <see cref="Silence"/> is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record TalkResult
{
    /// <summary>The reply that was read, or null when the commander was silent.</summary>
    /// <remarks>
    /// <para>Purpose: Carries what the commander said.</para>
    /// <para>When to use: Read when a round is stored.</para>
    /// <para>Expected outcome: Set only for a talk that spoke.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ParsedTalkReply? Reply { get; private init; }

    /// <summary>The reason for silence, or null when the commander spoke.</summary>
    /// <remarks>
    /// <para>Purpose: Says why nothing was said.</para>
    /// <para>When to use: Read when a result is logged.</para>
    /// <para>Expected outcome: Set only for a silent talk.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TalkSilence? Silence { get; private init; }

    /// <summary>The cost of the call in dollars.</summary>
    /// <remarks>
    /// <para>Purpose: Adds to the match's total.</para>
    /// <para>When to use: Read when a result is logged.</para>
    /// <para>Expected outcome: Zero when no call was made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double CostUsd { get; private init; }

    /// <summary>Makes the result of a talk that spoke.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two forms apart.</para>
    /// <para>When to use: When a reply was read.</para>
    /// <para>Expected outcome: A result with the reply.</para>
    /// <para>Exceptions: An argument null exception when the reply is null.</para>
    /// </remarks>
    /// <param name="reply">The reply.</param>
    /// <param name="costUsd">The cost of the call.</param>
    public static TalkResult Spoke(ParsedTalkReply reply, double costUsd)
    {
        ArgumentNullException.ThrowIfNull(reply);
        return new TalkResult { Reply = reply, CostUsd = costUsd };
    }

    /// <summary>Makes the result of a silent talk.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two forms apart.</para>
    /// <para>When to use: When nothing was said.</para>
    /// <para>Expected outcome: A result with the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">Why nothing was said.</param>
    /// <param name="costUsd">The cost of the call, or zero.</param>
    public static TalkResult Silent(TalkSilence reason, double costUsd = 0) => new() { Silence = reason, CostUsd = costUsd };
}
