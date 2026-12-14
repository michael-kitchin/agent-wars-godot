namespace AgentWars.Presentation.Replay;

/// <summary>What letting go of the slider asks for.</summary>
/// <remarks>
/// <para>Purpose: A press without a move changes nothing. Any other drag shows its chosen turn, also when that is the turn where the drag began, and a cancelled drag shows the turn where it began.</para>
/// <para>When to use: Returned by <see cref="SliderPreview.Release"/> and <see cref="SliderPreview.Cancel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Step">The step to show, or null when nothing changes.</param>
/// <param name="WaitForPreview">Whether a preview still loads and must finish before the step shows.</param>
public readonly record struct SliderRelease(int? Step, bool WaitForPreview);
