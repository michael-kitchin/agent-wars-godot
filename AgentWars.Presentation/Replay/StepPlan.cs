using System.Collections.Immutable;

namespace AgentWars.Presentation.Replay;

/// <summary>The ordered parts that lead the screen into one step.</summary>
/// <remarks>
/// <para>Purpose: Lets the rules of playing a timeline be tested without a screen.</para>
/// <para>When to use: Made by <see cref="StepPlans.For"/> and run by the client.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Parts">The parts, in order.</param>
/// <param name="Cuts">Whether the camera cuts instead of gliding.</param>
public sealed record StepPlan(ImmutableArray<StepPart> Parts, bool Cuts)
{
    /// <summary>Whether anything here takes time, so that Play waits for it.</summary>
    /// <remarks>
    /// <para>Purpose: A glide, a scene that loads, a turn or a beat are not over at once. A cut back to the world map is.</para>
    /// <para>When to use: By the client's playback.</para>
    /// <para>Expected outcome: True when the plan has such a part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TakesTime => Parts.Any(part => part is StepPart.PlayBattleEnd or StepPart.PlayTurn or StepPart.EnterBattle or StepPart.PlayBeat or StepPart.PlayOwnEnd || (part == StepPart.LeaveBattle && !Cuts));
}
