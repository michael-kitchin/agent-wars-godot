namespace AgentWars.Presentation.Map;

/// <summary>The longitude that map drawing is aligned to, which an owner holds.</summary>
/// <remarks>
/// <para>Purpose: Replaces the reference's module variables <c>setMapExtentReferenceLng</c>, <c>setBattleDrawReferenceLng</c> and <c>setBattleDrawReferenceSuspended</c>. The host, a client and parallel tests can share one process, so each owner keeps its own object.</para>
/// <para>When to use: The client's map view holds one and sets it when the map or a battle loads. It is not thread-safe, and belongs to the thread that draws.</para>
/// <para>Expected outcome: <see cref="Longitude"/> is the battle value when it is set and not suspended, and the regional value otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DrawReference
{
    /// <summary>The reference longitude of the loaded regional map.</summary>
    /// <remarks>
    /// <para>Purpose: The frame that the strategic map is drawn in. Null on the global map.</para>
    /// <para>When to use: Set it when a map extent is applied.</para>
    /// <para>Expected outcome: Null until set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? RegionalLongitude { get; set; }

    /// <summary>The reference longitude of the battle that is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A battle may straddle 180 degrees, so it draws around its own reference.</para>
    /// <para>When to use: Set it when a battle opens, and clear it when the battle closes.</para>
    /// <para>Expected outcome: Null when no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? BattleLongitude { get; set; }

    /// <summary>Whether the battle reference is set aside for now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the new-game preview draw another map in its own frame while a battle waits underneath.</para>
    /// <para>When to use: Set it when the preview opens over a battle, and clear it when the battle view returns.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsBattleSuspended { get; set; }

    /// <summary>The longitude to draw around now.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>drawReferenceLng</c>.</para>
    /// <para>When to use: Whenever a shape is aligned for drawing.</para>
    /// <para>Expected outcome: The battle longitude when set and not suspended, otherwise the regional one, which may be null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? Longitude => BattleLongitude is not null && !IsBattleSuspended ? BattleLongitude : RegionalLongitude;
}
