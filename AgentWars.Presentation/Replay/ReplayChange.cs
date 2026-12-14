namespace AgentWars.Presentation.Replay;

/// <summary>What the screen must do now, and for which step.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="ReplaySequence"/>. The label, the slider, the turn field and the top bar change to the step when the change comes, also when an animation only starts.</para>
/// <para>When to use: Returned by the sequence's methods.</para>
/// <para>Expected outcome: An immutable value. <see cref="Step"/> is only meaningful when <see cref="Kind"/> is not <see cref="ReplayChangeKind.None"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What to do.</param>
/// <param name="Step">The step to show, from 0.</param>
public readonly record struct ReplayChange(ReplayChangeKind Kind, int Step)
{
    /// <summary>The answer that asks for nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Most ticks change nothing.</para>
    /// <para>When to use: By the sequence.</para>
    /// <para>Expected outcome: Kind <see cref="ReplayChangeKind.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ReplayChange Nothing => default;

    /// <summary>Tells whether the screen has to do anything.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the caller a comparison.</para>
    /// <para>When to use: After each call into the sequence.</para>
    /// <para>Expected outcome: True for a show or an animation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsChange => Kind != ReplayChangeKind.None;
}
