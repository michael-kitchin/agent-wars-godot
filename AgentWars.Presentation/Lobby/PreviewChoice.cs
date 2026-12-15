namespace AgentWars.Presentation.Lobby;

/// <summary>The settle and handover rules of the map preview.</summary>
/// <remarks>
/// <para>Purpose: A choice of map waits 400 ms for the player to settle, then loads once. Another choice cancels the load. Start takes the finished or the running load of the chosen map, so exactly one owner holds each map.</para>
/// <para>When to use: By the client's preview, fed the clock in milliseconds.</para>
/// <para>Expected outcome: Pure decisions. The class loads nothing itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PreviewChoice
{
    /// <summary>How long a choice must stand before it loads.</summary>
    public const long SettleMilliseconds = 400;

    /// <summary>The map the player last chose.</summary>
    private string? _chosen;

    /// <summary>When the choice was made, in milliseconds.</summary>
    private long _chosenAt;

    /// <summary>The map that loads now.</summary>
    private string? _loading;

    /// <summary>The map that is loaded.</summary>
    private string? _loaded;

    /// <summary>The map that is chosen, or null.</summary>
    /// <remarks>
    /// <para>Purpose: What the preview is meant to show.</para>
    /// <para>When to use: Read by the client to name the map while it loads.</para>
    /// <para>Expected outcome: The last choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Chosen => _chosen;

    /// <summary>The map that is loaded and shown, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The loaded map's id, which a different choice leaves in place until its own is ready.</para>
    /// <para>When to use: Read by the client.</para>
    /// <para>Expected outcome: Null until a load finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Loaded => _loaded;

    /// <summary>Takes a choice of map.</summary>
    /// <remarks>
    /// <para>Purpose: Restarts the settle time. The same choice again changes nothing, and a choice of the map that is already loaded or loading needs no load.</para>
    /// <para>When to use: When the map or the region changes. Calling it with null means there is no map.</para>
    /// <para>Expected outcome: The step that follows, which cancels a load of another map at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The chosen map, or null.</param>
    /// <param name="nowMilliseconds">The clock.</param>
    /// <returns>Whether a load of another map must be cancelled now.</returns>
    public PreviewStep Choose(string? mapId, long nowMilliseconds)
    {
        if (string.Equals(mapId, _chosen, StringComparison.Ordinal))
        {
            return default;
        }

        _chosen = mapId;
        _chosenAt = nowMilliseconds;
        bool cancel = _loading is not null && !string.Equals(_loading, mapId, StringComparison.Ordinal);
        if (cancel)
        {
            _loading = null;
        }

        return new PreviewStep(null, cancel);
    }

    /// <summary>Asks what to do at this time.</summary>
    /// <remarks>
    /// <para>Purpose: Once the choice has stood for 400 ms and its map is neither loaded nor loading, the load begins.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The map to load, once, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nowMilliseconds">The clock.</param>
    /// <returns>The step.</returns>
    public PreviewStep Tick(long nowMilliseconds)
    {
        if (_chosen is null || nowMilliseconds - _chosenAt < SettleMilliseconds)
        {
            return default;
        }

        if (string.Equals(_loaded, _chosen, StringComparison.Ordinal) || string.Equals(_loading, _chosen, StringComparison.Ordinal))
        {
            return default;
        }

        _loading = _chosen;
        return new PreviewStep(_chosen, false);
    }

    /// <summary>Records that a load finished.</summary>
    /// <remarks>
    /// <para>Purpose: The loaded map is the one that finished, which may no longer be the chosen one.</para>
    /// <para>When to use: When the load of <paramref name="mapId"/> completes without cancellation.</para>
    /// <para>Expected outcome: <see cref="Loaded"/> names the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map that loaded.</param>
    public void Finished(string mapId)
    {
        if (string.Equals(_loading, mapId, StringComparison.Ordinal))
        {
            _loading = null;
        }

        _loaded = mapId;
    }

    /// <summary>Records that the loaded map and the running load went away.</summary>
    /// <remarks>
    /// <para>Purpose: A replaced, freed or handed over map is no longer the preview's, and neither is a load that a start took over.</para>
    /// <para>When to use: When the preview frees its map or gives it to a start.</para>
    /// <para>Expected outcome: <see cref="Loaded"/> is null and no load runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Released()
    {
        _loaded = null;
        _loading = null;
    }

    /// <summary>Decides where a start gets its map.</summary>
    /// <remarks>
    /// <para>Purpose: One load runs at a time, and Start takes the loaded map or the running load of the chosen map.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: <see cref="PreviewStartKind.UseLoaded"/> or <see cref="PreviewStartKind.UseRunning"/> when the choice matches, otherwise <see cref="PreviewStartKind.LoadNow"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map the start is for.</param>
    /// <returns>The kind.</returns>
    public PreviewStartKind Start(string mapId)
    {
        if (string.Equals(_loaded, mapId, StringComparison.Ordinal))
        {
            return PreviewStartKind.UseLoaded;
        }

        return string.Equals(_loading, mapId, StringComparison.Ordinal) ? PreviewStartKind.UseRunning : PreviewStartKind.LoadNow;
    }
}
