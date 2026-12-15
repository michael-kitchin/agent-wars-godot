namespace AgentWars.Presentation.Lobby;

/// <summary>How a start gets its map.</summary>
/// <remarks>
/// <para>Purpose: Start reuses the loaded map, or the load that still runs, and loads only when nothing fits.</para>
/// <para>When to use: As the answer of <see cref="PreviewChoice.Start"/>.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PreviewStartKind
{
    /// <summary>The preview's map is loaded and is the chosen one.</summary>
    UseLoaded,

    /// <summary>The preview's load of the chosen map still runs.</summary>
    UseRunning,

    /// <summary>No load of the chosen map exists, so the start makes its own.</summary>
    LoadNow,
}
