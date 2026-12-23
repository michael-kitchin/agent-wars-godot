using System.Collections.Immutable;
using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Builds name features and boxes for the tests of the name rules.</summary>
/// <remarks>
/// <para>Purpose: The reference's tests build features by hand with the same few fields. One builder keeps the ported cases as short as theirs.</para>
/// <para>When to use: From every test of the name rules.</para>
/// <para>Expected outcome: Features whose bounds are taken from their anchors, as the pack reader does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlaceNameTestData
{
    /// <summary>Makes one anchor.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>anchor</c>.</para>
    /// <para>When to use: To list the anchors of a feature.</para>
    /// <para>Expected outcome: The anchor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude.</param>
    /// <param name="longitude">The longitude.</param>
    /// <param name="radius">The radius in meters.</param>
    public static PlaceNameAnchor Anchor(double latitude, double longitude, double radius) => new(latitude, longitude, radius);

    /// <summary>Makes a feature with rank 0.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>feature</c> and <c>named</c>.</para>
    /// <para>When to use: To build the input of a placement.</para>
    /// <para>Expected outcome: A feature with the given fields and the bounds of its anchors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The id.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="anchors">The anchors.</param>
    /// <param name="name">The name, the id when null.</param>
    /// <param name="minZoom">The smallest zoom.</param>
    /// <param name="narrow">The narrow flag.</param>
    public static PlaceNameFeature Feature(string id, PlaceNameKind kind, PlaceNameAnchor[] anchors, string? name = null, double minZoom = 1, bool narrow = false)
    {
        var bounds = new PlaceNameBounds(anchors.Min(a => a.Longitude), anchors.Min(a => a.Latitude), anchors.Max(a => a.Longitude), anchors.Max(a => a.Latitude));
        return new PlaceNameFeature { Id = id, Kind = kind, Name = name ?? id, Rank = 0, MinZoom = minZoom, Anchors = [.. anchors], Narrow = narrow, Bounds = bounds };
    }

    /// <summary>Makes a water feature with one anchor at the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the reference tests' <c>water</c>.</para>
    /// <para>When to use: For the tests of the water rules.</para>
    /// <para>Expected outcome: A feature named for its kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The water kind.</param>
    /// <param name="radius">The radius in meters.</param>
    /// <param name="minZoom">The smallest zoom.</param>
    /// <param name="narrow">The narrow flag.</param>
    public static PlaceNameFeature Water(PlaceNameKind kind, double radius, double minZoom, bool narrow) =>
        Feature(kind.ToString(), kind, [Anchor(0, 0, radius)], null, minZoom, narrow);
}
