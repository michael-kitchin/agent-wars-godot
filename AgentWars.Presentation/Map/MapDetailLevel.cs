using System.Collections.Immutable;

namespace AgentWars.Presentation.Map;

/// <summary>What the map shows at one camera distance.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's rules of which names and borders a view draws (<c>visibleLabelKinds</c> and <c>adminBorderGroupsForView</c>). The zoom decides the world view: national borders and country names from zoom 4. The detail view, which is on when the hex in the middle of the view fills most of it, adds state borders, roads, railways and cities, and shows national borders at any zoom.</para>
/// <para>When to use: Once a frame, from <see cref="MapZoom.Of"/> and the detail view's answer.</para>
/// <para>Expected outcome: An immutable value that compares by its two fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Zoom">The reference's zoom for the camera's distance.</param>
/// <param name="IsDetail">Whether the detail view is on.</param>
public sealed record MapDetailLevel(double Zoom, bool IsDetail)
{
    /// <summary>Whether national borders and country names show.</summary>
    /// <remarks>
    /// <para>Purpose: Zoom 4 or more, or the detail view.</para>
    /// <para>When to use: By the border and name layers.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsNationalBorders => IsDetail || Zoom >= MapZoom.CountryZoom;

    /// <summary>Whether state borders and state names show.</summary>
    /// <remarks>
    /// <para>Purpose: Only in the detail view.</para>
    /// <para>When to use: By the border and name layers.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsStateBorders => IsDetail;

    /// <summary>Whether roads and railways show.</summary>
    /// <remarks>
    /// <para>Purpose: Only in the detail view.</para>
    /// <para>When to use: By the road and railway layer.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsRoadsAndRailways => IsDetail;

    /// <summary>Whether city names and the yellow city disks show.</summary>
    /// <remarks>
    /// <para>Purpose: Only in the detail view.</para>
    /// <para>When to use: By the name layer and the city marks.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsCities => IsDetail;

    /// <summary>Gives the border groups that the view draws.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>adminBorderGroupsForView</c>: the country groups when national borders show, then the state groups when state borders do.</para>
    /// <para>When to use: By the border layer, to pick which groups to read.</para>
    /// <para>Expected outcome: Nothing, the country groups, or all four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AdminBorderGroup> BorderGroups
    {
        get
        {
            var groups = ImmutableArray.CreateBuilder<AdminBorderGroup>();
            if (ShowsNationalBorders)
            {
                groups.Add(AdminBorderGroup.Country);
                groups.Add(AdminBorderGroup.CountryDisputed);
            }

            if (ShowsStateBorders)
            {
                groups.Add(AdminBorderGroup.State);
                groups.Add(AdminBorderGroup.StateDisputed);
            }

            return groups.ToImmutable();
        }
    }

    /// <summary>Whether the city names show, given whether the player has hidden them.</summary>
    /// <remarks>
    /// <para>Purpose: While the key T is held, city names give way to the hex codes, and they come back when it is released. Only the names hide: the yellow disks follow <see cref="ShowsCities"/> alone.</para>
    /// <para>When to use: By the name layer, each time it works out its names.</para>
    /// <para>Expected outcome: True only in the detail view and while the names are not hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cityNamesShown">False while the city names are hidden.</param>
    public bool ShowsCityNames(bool cityNamesShown) => ShowsCities && cityNamesShown;

    /// <summary>Whether a kind of ground line shows.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the layer that draws ribbons one answer for each kind: the coastline always, national borders from <see cref="ShowsNationalBorders"/>, state borders from <see cref="ShowsStateBorders"/>, and roads and railways from <see cref="ShowsRoadsAndRailways"/>. Disputed borders follow their own kind.</para>
    /// <para>When to use: By the line layer, each time the level changes.</para>
    /// <para>Expected outcome: A flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public bool ShowsKind(GroundLineKind kind) => kind switch
    {
        GroundLineKind.Coastline => true,
        GroundLineKind.NationalBorder or GroundLineKind.DisputedNationalBorder => ShowsNationalBorders,
        GroundLineKind.StateBorder or GroundLineKind.DisputedStateBorder => ShowsStateBorders,
        _ => ShowsRoadsAndRailways,
    };

    /// <summary>Makes the level for a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: Joins <see cref="MapZoom.Of"/> with the detail view's answer.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="unitsPerMeter">The frame's world units for one meter.</param>
    /// <param name="isDetail">Whether the detail view is on.</param>
    public static MapDetailLevel At(double distance, double unitsPerMeter, bool isDetail) => new(MapZoom.Of(distance, unitsPerMeter), isDetail);
}
