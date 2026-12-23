using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Names;

/// <summary>Works out which names to draw, where and in what style, for one frame.</summary>
/// <remarks>
/// <para>Purpose: Puts the ported rules together in this order: city names first, then the land names as the reference places and nudges them, then the water names, and last a step of our own that moves a place name off a city name or a reserved box. The reference knows nothing of the last two, so the ported functions are not changed for them, and with no city names and no reserved boxes the result equals the port's.</para>
/// <para>When to use: By the names layer, on a worker or in the frame, whenever its input changes.</para>
/// <para>Expected outcome: A pure function of its input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlaceNameFrame
{
    /// <summary>How near a place name may come to a city name or a reserved box, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Within it, the name tries another spot.</para>
    /// <para>When to use: By the last step.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double ClearancePx = 2.0;

    /// <summary>Works out the names of a frame.</summary>
    /// <remarks>
    /// <para>Purpose: See the type. The state names that bear the name of a city in view (its middle on the screen) are dropped before placement.</para>
    /// <para>When to use: Once for each frame of names.</para>
    /// <para>Expected outcome: The names and the memory for the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">What the frame is worked out from.</param>
    public static PlaceNameFrameResult Work(PlaceNameFrameInput input)
    {
        MapDetailLevel level = input.Level;
        IReadOnlyList<DrawnPlaceName> cities = CityNamePlacement.Place(input.Cities, level.Zoom, input.MeasureText);
        PlaceNameInput placement = PlacementInput(input);
        var keys = new HashSet<string>(input.Cities.Where(city => CityNameMatch.CenterIsInView(city.X, city.Y, input.View.Width, input.View.Height)).SelectMany(city => CityNameMatch.NamesIn(city.Text)).Select(CityNameMatch.Normalize), StringComparer.Ordinal);

        PlaceNameKind[] landKinds = [.. PlaceNameRules.VisibleLandKinds(level.Zoom, level.IsDetail)];
        IReadOnlyList<PlaceNameFeature> landCandidates = CityNameMatch.WithoutStatesNamedForCities([.. input.Features.Where(feature => PlaceNameRules.IsCandidate(feature, landKinds, level.Zoom) && input.Geography.Meets(feature))], keys);
        IReadOnlyList<PlacedPlaceName> placed = PlaceNamePlacement.Place(placement with { Features = landCandidates, Kinds = landKinds });
        IReadOnlyList<PlacedPlaceName> nudged = PlaceNameNudge.NudgeBroad(placed, input.View, input.Memory.LandShifts);

        PlaceNameKind[] waterKinds = [.. PlaceNameRules.VisibleWaterKinds(level.Zoom, level.IsDetail)];
        PlaceNameFeature[] waterCandidates = [.. input.Features.Where(feature => PlaceNameRules.IsCandidate(feature, waterKinds, level.Zoom) && input.Geography.Meets(feature))];
        IReadOnlyList<PlacedPlaceName> chosen = PlaceNamePlacement.ChooseAnchors(placement with { Features = waterCandidates, Kinds = waterKinds });
        IReadOnlyList<PlacedPlaceName> settled = WaterNamePlacement.Settle(chosen, input.View, [.. nudged.Select(label => label.Box)], input.Memory.WaterShifts);

        PlaceNameBox[] obstacles = [.. cities.Select(city => city.Box), .. input.Reserved];
        (List<PlacedPlaceName> clear, Dictionary<string, PlaceNameShift> clearance) = ClearOfObstacles([.. nudged.Select(name => (name, PlaceNameNudge.MaxShiftPx)), .. settled.Select(name => (name, WaterNamePlacement.MaxShiftPx))], obstacles, input);

        var anchors = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (PlacedPlaceName label in placed.Concat(chosen))
        {
            anchors[label.FeatureId] = label.AnchorIndex;
        }

        var memory = new PlaceNameMemory
        {
            Anchors = anchors,
            LandShifts = nudged.ToDictionary(label => label.FeatureId, label => label.Shift, StringComparer.Ordinal),
            WaterShifts = settled.ToDictionary(label => label.FeatureId, label => label.Shift, StringComparer.Ordinal),
            ClearanceShifts = clearance,
        };
        Dictionary<string, PlaceNameFeature> byId = landCandidates.Concat(waterCandidates).GroupBy(feature => feature.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        IEnumerable<DrawnPlaceName> drawn = clear.Select(name => Drawn(name, byId[name.FeatureId], level));
        return new PlaceNameFrameResult([.. drawn, .. cities], memory);
    }

    /// <summary>Builds the part of the placement input that land and water share.</summary>
    /// <remarks>
    /// <para>Purpose: The measure of a feature comes from its style at this zoom, and its anchors from the memory.</para>
    /// <para>When to use: By <see cref="Work"/>.</para>
    /// <para>Expected outcome: An input whose features and kinds are filled in by the caller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The frame's input.</param>
    private static PlaceNameInput PlacementInput(PlaceNameFrameInput input) => new()
    {
        Features = [],
        Kinds = [],
        Zoom = input.Level.Zoom,
        View = input.View,
        Project = input.Project,
        Measure = feature =>
        {
            PlaceNameStyle style = PlaceNameRules.StyleForView(feature.Kind, input.Level.Zoom, input.Level.IsDetail);
            return (input.MeasureText(PlaceNameRules.DisplayText(feature), style), style.SizePx);
        },
        PreviousAnchors = input.Memory.Anchors,
    };

    /// <summary>Moves the names that come near a city name or a reserved box.</summary>
    /// <remarks>
    /// <para>Purpose: The last step of our own. A name within 2 pixels of an obstacle tries its last shift, then the offsets within 60 pixels (36 for water) in order, and takes the first that is inside the view and clear of the obstacles, of the names that did not need to move and of the ones already moved. A name with no such spot is not drawn.</para>
    /// <para>When to use: By <see cref="Work"/>.</para>
    /// <para>Expected outcome: The names that stay, in their order, and the shifts that this step made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The land and water names with the farthest shift of each.</param>
    /// <param name="obstacles">The city boxes and the reserved boxes.</param>
    /// <param name="input">The frame's input.</param>
    private static (List<PlacedPlaceName> Kept, Dictionary<string, PlaceNameShift> Shifts) ClearOfObstacles(IReadOnlyList<(PlacedPlaceName Name, double MaxPx)> names, PlaceNameBox[] obstacles, PlaceNameFrameInput input)
    {
        var kept = new List<PlacedPlaceName>();
        var shifts = new Dictionary<string, PlaceNameShift>(StringComparer.Ordinal);
        if (obstacles.Length == 0)
        {
            return ([.. names.Select(pair => pair.Name)], shifts);
        }

        bool Touches(PlaceNameBox box) => obstacles.Any(obstacle => box.Meets(obstacle, ClearancePx));
        var settled = names.Where(pair => !Touches(pair.Name.Box)).Select(pair => pair.Name.Box).ToList();
        foreach ((PlacedPlaceName name, double maxPx) in names)
        {
            if (!Touches(name.Box))
            {
                kept.Add(name);
                continue;
            }

            IEnumerable<PlaceNameShift> tries = input.Memory.ClearanceShifts.TryGetValue(name.FeatureId, out PlaceNameShift last) ? PlaceNameNudge.OffsetsWithin(maxPx).Prepend(last) : PlaceNameNudge.OffsetsWithin(maxPx);
            foreach (PlaceNameShift shift in tries)
            {
                var box = new PlaceNameBox(name.X + shift.Dx, name.Y + shift.Dy, name.Width, name.Height);
                if (box.IsInsideInset(input.View) && !Touches(box) && !settled.Any(other => box.Meets(other, PlaceNameRules.CollisionPaddingPx)))
                {
                    kept.Add(name with { X = box.X, Y = box.Y });
                    shifts[name.FeatureId] = shift;
                    settled.Add(box);
                    break;
                }
            }
        }

        return (kept, shifts);
    }

    /// <summary>Makes the drawn form of a placed name.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the style and the opacity of the name's kind.</para>
    /// <para>When to use: By <see cref="Work"/>.</para>
    /// <para>Expected outcome: The name to draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The placed name.</param>
    /// <param name="feature">The feature it names.</param>
    /// <param name="level">The level of the frame.</param>
    private static DrawnPlaceName Drawn(PlacedPlaceName name, PlaceNameFeature feature, MapDetailLevel level) => new()
    {
        Key = name.FeatureId,
        Kind = name.Kind,
        Text = name.Text,
        X = name.X,
        Y = name.Y,
        Width = name.Width,
        Height = name.Height,
        Style = PlaceNameRules.StyleForView(name.Kind, level.Zoom, level.IsDetail),
        Opacity = PlaceNameRules.KindOpacity(name.Kind, level.Zoom, level.IsDetail),
        Anchor = feature.Anchors[name.AnchorIndex],
        OriginX = name.OriginX,
        OriginY = name.OriginY,
    };
}
