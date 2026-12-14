namespace AgentWars.Presentation.Settings;

/// <summary>Degrees per second for each rotation speed.</summary>
/// <remarks>
/// <para>Purpose: Normal is what the camera always did, Slow is half and Fast is double.</para>
/// <para>When to use: The camera rig reads it while Q or E is held.</para>
/// <para>Expected outcome: 30, 60 and 120.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RotationSteps
{
    /// <summary>The degrees per second of Normal.</summary>
    public const double NormalDegreesPerSecond = 60.0;

    /// <summary>Gives the degrees per second of a speed.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the three numbers.</para>
    /// <para>When to use: Each frame while a turn key is held.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="speed">The speed.</param>
    public static double DegreesPerSecond(RotationSpeed speed) => speed switch
    {
        RotationSpeed.Slow => NormalDegreesPerSecond / 2.0,
        RotationSpeed.Fast => NormalDegreesPerSecond * 2.0,
        _ => NormalDegreesPerSecond,
    };
}
