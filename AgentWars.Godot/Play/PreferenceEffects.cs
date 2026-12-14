using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>Applies the player's choices to what is on screen.</summary>
/// <remarks>
/// <para>Purpose: Keeps the code that turns a preference into an effect in one place.</para>
/// <para>When to use: When a match or replay opens, and when a choice changes.</para>
/// <para>Expected outcome: The camera turns, or does not, at the chosen speed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PreferenceEffects
{
    /// <summary>Sets the camera's rotation from the choices.</summary>
    /// <remarks>
    /// <para>Purpose: With rotation off, Q and E do nothing and Home still resets.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: The rig's rotation properties match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The camera rig.</param>
    /// <param name="preferences">The choices.</param>
    public static void Apply(Terrain.CameraRig rig, ClientPreferences preferences)
    {
        rig.RotationOn = preferences.RotationOn;
        rig.DegreesPerSecond = RotationSteps.DegreesPerSecond(preferences.RotationSpeed);
    }
}
