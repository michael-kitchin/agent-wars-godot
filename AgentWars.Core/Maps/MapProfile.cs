using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>What the game knows about a map before its hexes are loaded.</summary>
/// <remarks>
/// <para>Purpose: Holds the name, resolutions, economy, scalerank limits and side maximum of one map.</para>
/// <para>When to use: Make one with <see cref="MapCatalog.Global"/> or <see cref="RegionManifest.ToProfile"/>.</para>
/// <para>Expected outcome: An immutable profile.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The map ID, <c>global</c> or a regional ID.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="Resolutions">The strategic and tactical resolutions.</param>
/// <param name="Rules">The economy numbers.</param>
/// <param name="Scaleranks">The scalerank limits.</param>
/// <param name="MaxSides">The most sides a match on this map may have.</param>
public sealed record MapProfile(
    string Id, string DisplayName, MapResolutions Resolutions,
    MapRules Rules, MapScaleranks Scaleranks, int MaxSides)
{
    /// <summary>The share of its home's urban cells that a side must lose to lose its home on the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reference's global value, 0.8.</para>
    /// <para>When to use: By <see cref="HomeLossShare"/>.</para>
    /// <para>Expected outcome: 0.8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double GlobalHomeLossShare = 0.8;

    /// <summary>The share of its home's urban cells that a side must lose to lose its home on a regional map.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reference's regional value, 0.9.</para>
    /// <para>When to use: By <see cref="HomeLossShare"/>.</para>
    /// <para>Expected outcome: 0.9.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double RegionalHomeLossShare = 0.9;

    /// <summary>Whether this is the global map.</summary>
    /// <remarks>
    /// <para>Purpose: Lets rules tell the global map from a region.</para>
    /// <para>When to use: When a rule differs between them.</para>
    /// <para>Expected outcome: True when the ID is <c>global</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsGlobal => string.Equals(Id, MapCatalog.GlobalId, StringComparison.Ordinal);

    /// <summary>The share of urban cells that a side must lose to lose its home.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's control share, 0.8 on the global map and 0.9 elsewhere.</para>
    /// <para>When to use: By the home loss rule.</para>
    /// <para>Expected outcome: A number between 0 and 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double HomeLossShare => IsGlobal ? GlobalHomeLossShare : RegionalHomeLossShare;
}
