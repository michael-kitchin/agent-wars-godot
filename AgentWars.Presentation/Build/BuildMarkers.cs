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
/// <para>Purpose: Ports the build part of <c>syncBuildEntryButton</c>. A marker stands for each hex that the seat controls, has explored and that has production.</para>
/// <para>When to use: Each time the view, the selection or the zoom changes.</para>
/// <para>Expected outcome: Markers for the seat's own build hexes at every zoom, or none for an observer or a knocked-out seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildMarkers
{
    /// <summary>The tip of a marker.</summary>
    public const string BuildTip = "Build Units";

    /// <summary>Lists the markers.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own explored hexes that produce, in cell order, then the hexes where it can only hire.</para>
    /// <para>When to use: When a marker layer is refreshed.</para>
    /// <para>Expected outcome: One marker for each such hex. Empty for an observer and a knocked-out seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's view of the map.</param>
    /// <param name="selected">The hexes in the build selection.</param>
    /// <param name="hireHexes">The hexes where the seat can hire, which get a Hire marker or a combined tip.</param>
    public static ImmutableArray<BuildMarker> Of(HexTooltipContext context, IReadOnlySet<HexCell> selected, IReadOnlySet<HexCell> hireHexes)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(hireHexes);
        if (context.Viewer is not { } seat || context.State.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.Knockout is not null)
        {
            return [];
        }

        ImmutableArray<BuildMarker>.Builder markers = ImmutableArray.CreateBuilder<BuildMarker>();
        foreach (HexCell cell in context.State.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key).Order())
        {
            if (!IsBuildHex(context, cell))
            {
                continue;
            }

            ProductionLabel? label = ProductionLabels.Of(context, cell, InspectionLayers.Default, false);
            if (label is not null)
            {
                markers.Add(new BuildMarker(cell, label.Text, hireHexes.Contains(cell) ? HireTexts.BuildAndHireTip : BuildTip, selected.Contains(cell)));
            }
        }

        foreach (HexCell cell in hireHexes.Order().Where(cell => !IsBuildHex(context, cell)))
        {
            markers.Add(new BuildMarker(cell, BuildPopupTexts.Production(context.State.Infrastructure.GetValueOrDefault(cell).UrbanCells), HireTexts.MarkerTip, false, true));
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
