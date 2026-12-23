using System.Collections.Immutable;

namespace AgentWars.Presentation.Names;

/// <summary>One named place of the pack.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelFeature</c>. It holds what the rules need to decide whether, where and how the name is written.</para>
/// <para>When to use: Read from <see cref="PlaceNamePack"/>.</para>
/// <para>Expected outcome: A feature with at least one anchor.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PlaceNameFeature
{
    /// <summary>The feature's id, which is unique in the pack and is the last tie-break of every order.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the feature's id, which is unique in the pack and is the last tie-break of every order.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>The kind of name.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the kind of name.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameKind Kind { get; init; }

    /// <summary>The name as stored.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name as stored.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The rank, smaller first.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the rank, smaller first.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Rank { get; init; }

    /// <summary>The map zoom from which the name may show.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the map zoom from which the name may show.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double MinZoom { get; init; }

    /// <summary>The places where it may be written, the main one first.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the places where it may be written, the main one first.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<PlaceNameAnchor> Anchors { get; init; }

    /// <summary>True for a strait or other narrow water, which has no size test.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies true for a strait or other narrow water, which has no size test.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Narrow { get; init; }

    /// <summary>The box around the anchors.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the box around the anchors.</para>
    /// <para>When to use: Set it when a <see cref="PlaceNameFeature"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlaceNameBounds Bounds { get; init; }

    /// <summary>The largest radius of any anchor, in meters.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>largestAnchorRadiusM</c>. The largest piece decides whether the feature has room.</para>
    /// <para>When to use: By the rules and by the order of placement.</para>
    /// <para>Expected outcome: The largest radius, or 0 when none is above 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double LargestRadiusMeters => Anchors.Select(anchor => anchor.RadiusMeters).Prepend(0.0).Max();
}
