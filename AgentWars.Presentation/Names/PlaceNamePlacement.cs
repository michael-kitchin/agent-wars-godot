namespace AgentWars.Presentation.Names;

/// <summary>Chooses the anchor of each name and drops the names that would overlap.</summary>
/// <remarks>
/// <para>Purpose: Port of the reference's <c>mapLabelPlacement.ts</c>. Names are sorted by kind, rank, minimum zoom, room and id, and each takes the anchor of last frame, else the main one, else the one nearest the middle. Strings are compared with <see cref="StringComparer.Ordinal"/>, which is JavaScript's order for the ids of the pack.</para>
/// <para>When to use: For the land names of a frame, then again, without the overlap pass, for the water names.</para>
/// <para>Expected outcome: Pure functions of their input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlaceNamePlacement
{
    /// <summary>Chooses anchors and keeps the names that do not overlap a name of the same kind.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>placeMapLabels</c>. At most 150 names, in order, and a name that meets an earlier one of its own kind (4 pixels apart) is dropped. Names of different kinds may overlap, and the nudge deals with that.</para>
    /// <para>When to use: For the land names.</para>
    /// <para>Expected outcome: The placed names, in the order of <see cref="ChooseAnchors"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The candidates and the view.</param>
    public static IReadOnlyList<PlacedPlaceName> Place(PlaceNameInput input)
    {
        var placed = new List<PlacedPlaceName>();
        foreach (PlacedPlaceName label in ChooseAnchors(input))
        {
            if (placed.Count >= PlaceNameRules.MaxLandNames)
            {
                break;
            }

            if (placed.Any(other => other.Kind == label.Kind && label.Box.Meets(other.Box, PlaceNameRules.CollisionPaddingPx)))
            {
                continue;
            }

            placed.Add(label);
        }

        return placed;
    }

    /// <summary>Chooses an anchor for each candidate and sorts the result.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>chooseMapLabelAnchors</c>. A candidate with no usable anchor is left out.</para>
    /// <para>When to use: By <see cref="Place"/>, and by the water names, which are settled by <see cref="WaterNamePlacement"/>.</para>
    /// <para>Expected outcome: The chosen names, with no overlap test, in a stable order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The candidates and the view.</param>
    public static IReadOnlyList<PlacedPlaceName> ChooseAnchors(PlaceNameInput input)
    {
        var chosen = new List<(PlaceNameFeature Feature, PlacedPlaceName Label)>();
        foreach (PlaceNameFeature feature in input.Features)
        {
            if (!PlaceNameRules.IsCandidate(feature, input.Kinds, input.Zoom))
            {
                continue;
            }

            PlacedPlaceName? label = ChooseAnchor(feature, input);
            if (label is not null)
            {
                chosen.Add((feature, label));
            }
        }

        // OrderBy is stable, as JavaScript's sort is. List.Sort is not.
        return [.. chosen.OrderBy(pair => pair, Comparer<(PlaceNameFeature Feature, PlacedPlaceName Label)>.Create((left, right) => Compare(left.Feature, right.Feature))).Select(pair => pair.Label)];
    }

    /// <summary>Picks the anchor of one feature.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>chooseAnchor</c>. Usable anchors are inside the margin, and a fragment (not the main anchor) must be at least as tall as the text.</para>
    /// <para>When to use: By <see cref="ChooseAnchors"/>.</para>
    /// <para>Expected outcome: The last frame's anchor if usable, else the main anchor if usable, else the nearest to the view's middle, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feature">The feature.</param>
    /// <param name="input">The view.</param>
    private static PlacedPlaceName? ChooseAnchor(PlaceNameFeature feature, PlaceNameInput input)
    {
        (double width, double height) = input.Measure(feature);
        var usable = new List<(int Index, double X, double Y)>();
        for (int index = 0; index < feature.Anchors.Length; index++)
        {
            PlaceNameAnchor anchor = feature.Anchors[index];
            (double X, double Y)? point = input.Project(anchor.Latitude, anchor.Longitude);
            if (point is null || !new PlaceNameBox(point.Value.X, point.Value.Y, 0, 0).IsInsideInset(input.View))
            {
                continue;
            }

            if (index > 0 && anchor.RadiusMeters / PlaceNameRules.MetersPerPixel(input.Zoom) < height)
            {
                continue;
            }

            usable.Add((index, point.Value.X, point.Value.Y));
        }

        if (usable.Count == 0)
        {
            return null;
        }

        (int Index, double X, double Y) chosen = input.PreviousAnchors.TryGetValue(feature.Id, out int previous) && usable.Any(anchor => anchor.Index == previous)
            ? usable.First(anchor => anchor.Index == previous)
            : usable.Any(anchor => anchor.Index == 0) ? usable.First(anchor => anchor.Index == 0) : NearestMiddle(usable, input.View);
        return new PlacedPlaceName { FeatureId = feature.Id, Kind = feature.Kind, Text = PlaceNameRules.DisplayText(feature), X = chosen.X, Y = chosen.Y, Width = width, Height = height, AnchorIndex = chosen.Index, OriginX = chosen.X, OriginY = chosen.Y };
    }

    /// <summary>Finds the anchor nearest the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>nearestCenter</c>. The first of equal distances wins.</para>
    /// <para>When to use: When neither the old anchor nor the main one is usable.</para>
    /// <para>Expected outcome: One of the anchors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="usable">The usable anchors, at least one.</param>
    /// <param name="view">The view.</param>
    private static (int Index, double X, double Y) NearestMiddle(List<(int Index, double X, double Y)> usable, PlaceNameView view)
    {
        double Distance((int Index, double X, double Y) anchor) => Math.Pow(anchor.X - (view.Width / 2), 2) + Math.Pow(anchor.Y - (view.Height / 2), 2);
        (int Index, double X, double Y) best = usable[0];
        double bestDistance = Distance(best);
        foreach ((int Index, double X, double Y) anchor in usable)
        {
            double distance = Distance(anchor);
            if (distance < bestDistance)
            {
                best = anchor;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Orders two features for placement.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>compareChosen</c>: kind, rank, minimum zoom, then more room first, then id. The id comparison is ordinal, as the reference's <c>&lt;</c> on strings is.</para>
    /// <para>When to use: By <see cref="ChooseAnchors"/>.</para>
    /// <para>Expected outcome: A negative number when the left goes first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first feature.</param>
    /// <param name="right">The second feature.</param>
    private static int Compare(PlaceNameFeature left, PlaceNameFeature right)
    {
        int kind = left.Kind.CompareTo(right.Kind);
        if (kind != 0)
        {
            return kind;
        }

        int rank = left.Rank.CompareTo(right.Rank);
        if (rank != 0)
        {
            return rank;
        }

        int minZoom = left.MinZoom.CompareTo(right.MinZoom);
        if (minZoom != 0)
        {
            return minZoom;
        }

        int radius = right.LargestRadiusMeters.CompareTo(left.LargestRadiusMeters);
        return radius != 0 ? radius : string.CompareOrdinal(left.Id, right.Id);
    }
}
