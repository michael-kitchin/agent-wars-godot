namespace AgentWars.Presentation.Replay;

/// <summary>Where a replay stands and what it may do.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>replayNavigation.ts</c>. The rules that decide which controls work live here, so the screen only reads them. Nothing here knows a file or a screen.</para>
/// <para>When to use: Read from <see cref="ReplaySequence.Position"/> and passed to <see cref="ReplayPanelModel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StepCount">How many steps the replay has, one for each recorded turn and battle beat.</param>
/// <param name="Index">The step on screen, from 0.</param>
/// <param name="IsBusy">Whether a step is loading because of a request.</param>
/// <param name="IsPlaying">Whether the replay plays on by itself.</param>
public readonly record struct ReplayPosition(int StepCount, int Index, bool IsBusy, bool IsPlaying)
{
    /// <summary>Tells whether stepping back and rewinding work.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canStepBack</c>.</para>
    /// <para>When to use: To enable the Rewind and Step back buttons.</para>
    /// <para>Expected outcome: True when an earlier step exists and nothing is loading or playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStepBack => Index > 0 && !IsBusy && !IsPlaying;

    /// <summary>Tells whether stepping forward and fast forward work.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canStepForward</c>.</para>
    /// <para>When to use: To enable the Step forward and Fast forward buttons.</para>
    /// <para>Expected outcome: True when a later step exists and nothing is loading or playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStepForward => Index < StepCount - 1 && !IsBusy && !IsPlaying;

    /// <summary>Tells whether the Play button works.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canPlay</c>. While it plays the button is Pause and always works. Play is off on the last step, and it does not start over.</para>
    /// <para>When to use: To enable the Play and Pause button.</para>
    /// <para>Expected outcome: True while playing, otherwise when a later step exists and nothing is loading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanPlay => IsPlaying || (Index < StepCount - 1 && !IsBusy);

    /// <summary>Tells whether the slider and the step field work.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>canSeek</c>. They stay on while a step loads, so a drag can go on.</para>
    /// <para>When to use: To enable the slider and the step field.</para>
    /// <para>Expected outcome: True unless the replay is playing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanSeek => !IsPlaying;
}
