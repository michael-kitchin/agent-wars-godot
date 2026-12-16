namespace AgentWars.Presentation.Surface;

/// <summary>The shape of a camera glide's speed.</summary>
/// <remarks>
/// <para>Purpose: A wheel step starts fast and settles, so it eases out. A longer move such as Home eases in and out.</para>
/// <para>When to use: Pass one to <see cref="CameraGlide.Between"/>, and read it through <see cref="CameraEasing.Apply"/>.</para>
/// <para>Expected outcome: Two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CameraEase
{
    /// <summary>Starts fast and slows to a stop: <c>1 - (1 - s)^3</c>.</summary>
    EaseOut,

    /// <summary>Starts and ends slowly: a cubic in and out.</summary>
    EaseInOut,
}
