namespace AgentWars.Presentation.Splash;

/// <summary>What the client is doing while the startup splash shows.</summary>
/// <remarks>
/// <para>Purpose: The splash bar moves by these steps.</para>
/// <para>When to use: Returned by <see cref="SplashProgress.StageOf"/> and passed to <see cref="SplashProgress.Fraction"/>.</para>
/// <para>Expected outcome: One of the four, in the order declared.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SplashStage
{
    /// <summary>The installed maps are being read.</summary>
    ReadingMaps,

    /// <summary>The backdrop map's data is being read.</summary>
    ReadingMapData,

    /// <summary>The backdrop map's terrain is being built.</summary>
    BuildingTerrain,

    /// <summary>The title screen is ready.</summary>
    Done,
}
