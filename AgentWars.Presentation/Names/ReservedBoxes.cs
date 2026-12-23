namespace AgentWars.Presentation.Names;

/// <summary>Merges the boxes that place names keep clear of, from every layer that has labels on the map.</summary>
/// <remarks>
/// <para>Purpose: The names layer takes one list of reserved boxes. The inspection layer's hex codes, labels and icons and the build markers each have their own, and each layer replaces only its own.</para>
/// <para>When to use: One for each map. Each layer calls its own setter when its boxes change.</para>
/// <para>Expected outcome: After each setter the names layer is given the inspection boxes and then the marker boxes, in that order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="apply">Gives the names layer the merged list.</param>
public sealed class ReservedBoxes(Action<IReadOnlyList<PlaceNameBox>> apply)
{
    /// <summary>The inspection layer's boxes.</summary>
    private IReadOnlyList<PlaceNameBox> _inspection = [];

    /// <summary>The build markers' boxes.</summary>
    private IReadOnlyList<PlaceNameBox> _markers = [];

    /// <summary>Replaces the inspection layer's boxes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the other layer's boxes.</para>
    /// <para>When to use: When the inspection layer's boxes change.</para>
    /// <para>Expected outcome: The names layer gets the merged list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="boxes">The boxes in screen pixels.</param>
    public void SetInspection(IReadOnlyList<PlaceNameBox> boxes)
    {
        _inspection = boxes;
        Send();
    }

    /// <summary>Replaces the build markers' boxes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the other layer's boxes.</para>
    /// <para>When to use: When the markers' set or their positions change.</para>
    /// <para>Expected outcome: The names layer gets the merged list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="boxes">The boxes in screen pixels.</param>
    public void SetMarkers(IReadOnlyList<PlaceNameBox> boxes)
    {
        _markers = boxes;
        Send();
    }

    private void Send() => apply([.. _inspection, .. _markers]);
}
