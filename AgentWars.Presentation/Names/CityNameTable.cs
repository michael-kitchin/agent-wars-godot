using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Names;

/// <summary>The named city cells of a map, ready to be placed on the screen.</summary>
/// <remarks>
/// <para>Purpose: Cuts the work of a frame of city names. The cells and their sizes are worked out once when the map is loaded, and each frame only projects them.</para>
/// <para>When to use: Built once for a map, on a worker, then asked for the cells near the view.</para>
/// <para>Expected outcome: The cells of explored strategic hexes whose middle is near the view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityNameTable
{
    /// <summary>How far outside the view a cell may be and still be placed, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws a cell whose hex meets the view, though the middle is outside it. A margin of a cell or so keeps its name, which sits above the middle, from popping in at the edge.</para>
    /// <para>When to use: By <see cref="Spots"/>.</para>
    /// <para>Expected outcome: 120.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double MarginPx = 120.0;

    /// <summary>The named cells.</summary>
    /// <remarks>
    /// <para>Purpose: Read each frame.</para>
    /// <para>When to use: By <see cref="Spots"/>.</para>
    /// <para>Expected outcome: One entry for each cell of the map's city names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableArray<CityNameEntry> _entries;

    /// <summary>Makes the table of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the middle and the span of each named cell with <see cref="HexSpan"/>.</para>
    /// <para>When to use: Once for a map, on a worker.</para>
    /// <para>Expected outcome: A table sorted by cell id, so that a frame's result does not depend on the order of the map's dictionary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="only">The cells to keep, or null for every named cell. A battle keeps the names of its own cells, because the frame shows no others.</param>
    public CityNameTable(GameMap map, SurfaceFrame frame, IReadOnlySet<HexCell>? only = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        int strategic = map.Profile.Resolutions.Strategic;
        _entries =
        [
            .. map.CityNames
                .Where(pair => only is null || only.Contains(pair.Key))
                .OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal)
                .Select(pair =>
                {
                    (WorldPoint center, double span) = HexSpan.Of(frame, pair.Key);
                    return new CityNameEntry(pair.Key.ToString(), pair.Value, HexGrid.Parent(pair.Key, strategic), center.X, center.Z, span);
                }),
        ];
    }

    /// <summary>The number of named cells.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests and logs say how many there are.</para>
    /// <para>When to use: After the table is made.</para>
    /// <para>Expected outcome: The size of the map's city names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => _entries.Length;

    /// <summary>The named cells.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the layer find a cell by its id.</para>
    /// <para>When to use: After the table is made.</para>
    /// <para>Expected outcome: One entry for each cell, sorted by id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CityNameEntry> Entries => _entries;

    /// <summary>Gives the city names to place in a frame.</summary>
    /// <remarks>
    /// <para>Purpose: Projects each explored named cell and keeps those whose middle is within a margin of the view.</para>
    /// <para>When to use: In the detail view, once for each frame of names.</para>
    /// <para>Expected outcome: One spot for each cell, in the table's order, with its span in screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="explored">Tells whether a strategic hex is explored.</param>
    /// <param name="project">Gives the screen point and the pixels for each world unit of a cell's middle, or null.</param>
    /// <param name="view">The view.</param>
    public ImmutableArray<CityNameSpot> Spots(Func<HexCell, bool> explored, Func<CityNameEntry, (double X, double Y, double Scale)?> project, PlaceNameView view)
    {
        ArgumentNullException.ThrowIfNull(explored);
        ArgumentNullException.ThrowIfNull(project);
        ImmutableArray<CityNameSpot>.Builder spots = ImmutableArray.CreateBuilder<CityNameSpot>();
        foreach (CityNameEntry entry in _entries)
        {
            if (!explored(entry.Parent) || project(entry) is not { } at)
            {
                continue;
            }

            if (at.X < -MarginPx || at.X > view.Width + MarginPx || at.Y < -MarginPx || at.Y > view.Height + MarginPx)
            {
                continue;
            }

            spots.Add(new CityNameSpot(entry.Key, entry.Text, at.X, at.Y, entry.Span * at.Scale));
        }

        return spots.ToImmutable();
    }
}
