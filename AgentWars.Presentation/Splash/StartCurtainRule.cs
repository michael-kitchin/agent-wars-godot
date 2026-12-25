namespace AgentWars.Presentation.Splash;

/// <summary>Tells which start goes without the loading screen.</summary>
/// <remarks>
/// <para>Purpose: The global map is loaded at startup, so a start on it has nothing to wait behind a loading screen for.</para>
/// <para>When to use: When Start is pressed on the new-game screen.</para>
/// <para>Expected outcome: Yes only for the global map while its preview is drawn. A regional map, or a global map that is still loading, keeps the loading screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StartCurtainRule
{
    /// <summary>The ID of the global map.</summary>
    public const string GlobalMapId = "global";

    /// <summary>Tells whether a start skips the loading screen.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the client and its test.</para>
    /// <para>When to use: Before the start takes the preview's map.</para>
    /// <para>Expected outcome: True for the drawn global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map the start is for.</param>
    /// <param name="previewDrawn">Whether the preview has that map drawn.</param>
    /// <returns>Whether the loading screen is skipped.</returns>
    public static bool SkipsLoading(string mapId, bool previewDrawn) => previewDrawn && string.Equals(mapId, GlobalMapId, StringComparison.Ordinal);
}
