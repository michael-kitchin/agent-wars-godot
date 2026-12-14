namespace AgentWars.Presentation.Replay;

/// <summary>What the screen must do after the replay's rules changed.</summary>
/// <remarks>
/// <para>Purpose: Names the three answers of <see cref="ReplaySequence"/>.</para>
/// <para>When to use: In <see cref="ReplayChange.Kind"/>.</para>
/// <para>Expected outcome: One of the three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReplayChangeKind
{
    /// <summary>Nothing changes on the screen.</summary>
    None,

    /// <summary>Show the step at once, with no animation.</summary>
    Show,

    /// <summary>Show the step's turn and start the animation that leads into it.</summary>
    Animate,
}
