using System.Collections.Immutable;

namespace AgentWars.Presentation.Names;

/// <summary>One named place of the pack.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelFeature</c>. It holds what the rules need to decide whether, where and how the name is written.</para>
/// <para>When to use: Read from <see cref="PlaceNamePack"/>.</para>
/// <para>Expected outcome: A feature with at least one anchor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The feature's id, which is unique in the pack and is the last tie-break of every order.</param>
/// <param name="Kind">The kind of name.</param>
/// <param name="Name">The name as stored.</param>
/// <param name="Rank">The rank, smaller first.</param>
/// <param name="MinZoom">The map zoom from which the name may show.</param>
/// <param name="Anchors">The places where it may be written, the main one first.</param>
/// <param name="Narrow">True for a strait or other narrow water, which has no size test.</param>
/// <param name="Bounds">The box around the anchors.</param>
public sealed record PlaceNameFeature(
    string Id,
    PlaceNameKind Kind,
    string Name,
    double Rank,
    double MinZoom,
    ImmutableArray<PlaceNameAnchor> Anchors,
    bool Narrow,
    PlaceNameBounds Bounds)
{
    /// <summary>The largest radius of any anchor, in meters.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>largestAnchorRadiusM</c>. The largest piece decides whether the feature has room.</para>
    /// <para>When to use: By the rules and by the order of placement.</para>
    /// <para>Expected outcome: The largest radius, or 0 when none is above 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double LargestRadiusMeters => Anchors.Select(anchor => anchor.RadiusMeters).Prepend(0.0).Max();
}
