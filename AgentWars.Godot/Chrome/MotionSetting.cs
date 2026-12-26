using AgentWars.Presentation.Settings;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Answers whether motion is reduced, for every slide and frame that needs to know.</summary>
/// <remarks>
/// <para>Purpose: Joins the Reduce motion setting of the Settings tab with the system's request for reduced animation, through <see cref="ReducedMotion"/>. Nothing is cached, so a change in either applies at once.</para>
/// <para>When to use: Whenever a panel slides, a line is drawn or the camera glides.</para>
/// <para>Expected outcome: <see cref="Reduced"/> is true when the choice or the system says so.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MotionSetting
{
    /// <summary>Gets or sets the choice that the settings file and the Settings dialog keep.</summary>
    /// <remarks>
    /// <para>Purpose: The client's settings put the choice here when they are read and when one is saved.</para>
    /// <para>When to use: By the settings only.</para>
    /// <para>Expected outcome: System until a file says otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MotionChoice Choice { get; set; } = MotionChoice.System;

    /// <summary>Gets whether motion is reduced now.</summary>
    /// <remarks>
    /// <para>Purpose: Read when a slide or a frame needs it.</para>
    /// <para>When to use: At any time on the main thread.</para>
    /// <para>Expected outcome: The rule's answer for the choice and the system's request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static bool Reduced => ReducedMotion.IsOn(Choice, DisplayServer.AccessibilityShouldReduceAnimation() == 1);
}
