using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>Answers a <see cref="ReplayBeatRequest"/>.</summary>
/// <remarks>
/// <para>Purpose: Gives one recorded beat of the open battle, cut to what the client's seat may see.</para>
/// <para>When to use: Sent only to the client that asked.</para>
/// <para>Expected outcome: Carries the request number. With <see cref="Failed"/> or a <see cref="Refusal"/>, the view is null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number of the request that this answers.</param>
/// <param name="Beat">The beat that was asked for.</param>
/// <param name="View">The battle at the start of the beat, or null when the request failed or was refused.</param>
public sealed record ReplayBeatUpdate(int Request, int Beat, BattleView? View) : HostMessage
{
    /// <summary>Gets the battle at the start of the beat before, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client play the beat that led here.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Null on the first beat, or when the beat before left no frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleView? ViewBefore { get; init; }

    /// <summary>Gets the playback of the beat that led here, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The dice and moves.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: The playback as the battle's sight rule lets this seat see it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatPlayback? Playback { get; init; }

    /// <summary>Gets a value saying that the host could not read the beat.</summary>
    /// <remarks>
    /// <para>Purpose: A failed read still answers, so the client never waits.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: False for an answer with a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed { get; init; }

    /// <summary>Gets the sentence for the player when the host refused the request.</summary>
    /// <remarks>
    /// <para>Purpose: Says why, with the request's number.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Null when the request was served.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; init; }
}
