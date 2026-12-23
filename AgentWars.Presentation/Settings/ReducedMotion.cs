namespace AgentWars.Presentation.Settings;

/// <summary>Decides whether motion is reduced.</summary>
/// <remarks>
/// <para>Purpose: One rule for the Reduce motion setting and the system's request, so every slide and frame asks the same question.</para>
/// <para>When to use: Whenever a panel slides, a line is drawn or the camera glides.</para>
/// <para>Expected outcome: The system's answer for System, true for Reduced and false for Full.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReducedMotion
{
    /// <summary>Tells whether motion is reduced now.</summary>
    /// <remarks>
    /// <para>Purpose: A single checkbox could not turn reduction off where the system asks for it, so the setting has three values.</para>
    /// <para>When to use: Each time the answer is needed.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The setting.</param>
    /// <param name="systemAsks">Whether the operating system asks for reduced animation.</param>
    public static bool IsOn(MotionChoice choice, bool systemAsks) => choice switch
    {
        MotionChoice.Reduced => true,
        MotionChoice.Full => false,
        _ => systemAsks,
    };
}
