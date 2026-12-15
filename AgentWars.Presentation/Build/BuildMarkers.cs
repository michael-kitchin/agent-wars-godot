using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Build;

/// <summary>Decides which hexes have a build marker and what it says.</summary>
/// <remarks>
/// <para>Purpose: Ports the build part of <c>syncBuildEntryButton</c>. A marker shows on each hex that the seat controls, has explored and that has production, once the camera is at least one zoom level closer than the opening view (<see cref="ZoomShown"/>). The reference's level is a factor of two, so the distance halves. A marker replaces the hex's production label.</para>
/// <para>When to use: Each time the view, the selection or the zoom changes.</para>
/// <para>Expected outcome: Markers for the seat's own build hexes, or none for an observer, a knocked-out seat, a zoom that is too far, or while dice chips show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildMarkers
{
    /// <summary>The share of the opening distance at which the markers appear.</summary>
    public const double ZoomShare = 0.5;

    /// <summary>The tip of a marker.</summary>
    public const string BuildTip = "Build Units";

    /// <summary>Tells whether the camera is close enough to show markers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows them at its default zoom plus two wheel steps of half a level, which is a factor of two.</para>
    /// <para>When to use: Each frame that the camera moves.</para>
    /// <para>Expected outcome: True when the distance is at most half the opening distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="openingDistance">The distance of the opening view.</param>
    public static bool ZoomShown(double distance, double openingDistance) => distance <= openingDistance * ZoomShare + 1e-9;

    /// <summary>Lists the markers.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own explored hexes that produce, in cell order, then the hexes where it can only hire.</para>
    /// <para>When to use: When a marker layer is refreshed.</para>
    /// <para>Expected outcome: One marker for each such hex. Empty while <paramref name="hidden"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's view of the map.</param>
    /// <param name="board">The board, which says where units and glyphs are.</param>
    /// <param name="selected">The hexes in the build selection.</param>
    /// <param name="hidden">Whether markers are hidden now: playback shows dice chips, or the zoom is too far.</param>
    /// <param name="hireHexes">The hexes where the seat can hire, which get a Hire marker or a combined tip.</param>
    public static ImmutableArray<BuildMarker> Of(HexTooltipContext context, MapBoard board, IReadOnlySet<HexCell> selected, bool hidden, IReadOnlySet<HexCell> hireHexes)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(hireHexes);
        if (hidden || context.Viewer is not { } seat || context.State.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.Knockout is not null)
        {
            return [];
        }

        HashSet<HexCell> glyphs = [.. InfraMarks.Strategic(board).Select(infra => infra.Cell)];
        ImmutableArray<BuildMarker>.Builder markers = ImmutableArray.CreateBuilder<BuildMarker>();
        foreach (HexCell cell in context.State.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).Order())
        {
            if (!IsBuildHex(context, cell))
            {
                continue;
            }

            bool crowded = board.PileAt(cell) is not null || glyphs.Contains(cell);
            ProductionLabel? label = ProductionLabels.Of(context, cell, InspectionLayers.Default, crowded);
            if (label is not null)
            {
                markers.Add(new BuildMarker(cell, label.Text, hireHexes.Contains(cell) ? HireTexts.BuildAndHireTip : BuildTip, selected.Contains(cell), crowded));
            }
        }

        foreach (HexCell cell in hireHexes.Order().Where(cell => !IsBuildHex(context, cell)))
        {
            bool crowded = board.PileAt(cell) is not null || glyphs.Contains(cell);
            markers.Add(new BuildMarker(cell, BuildPopupTexts.Production(context.State.Infrastructure.GetValueOrDefault(cell).UrbanCells), HireTexts.MarkerTip, false, crowded, true));
        }

        return markers.ToImmutable();
    }

    /// <summary>Tells whether a hex has a build marker when markers show.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isStrategicHexHumanUrbanProduction</c> with the explored test: the seat controls it, has explored it, and it has production.</para>
    /// <para>When to use: For the markers and for the click rules of a build selection.</para>
    /// <para>Expected outcome: True for such a hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's view of the map.</param>
    /// <param name="cell">The hex.</param>
    public static bool IsBuildHex(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Viewer is { } seat
            && context.State.Control.TryGetValue(cell, out Owner controller)
            && controller == Owner.Of(seat)
            && context.IsExplored(cell)
            && context.State.Infrastructure.TryGetValue(cell, out HexInfrastructure infra)
            && infra.UrbanCells > 0;
    }
}
