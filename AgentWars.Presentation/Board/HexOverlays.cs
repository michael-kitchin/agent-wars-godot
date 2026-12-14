using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Board;

/// <summary>Lists what the map writes on its hexes.</summary>
/// <remarks>
/// <para>Purpose: Joins the status icons, the hex codes and the production labels for the layers that are on.</para>
/// <para>When to use: When a view arrives or the layers change, never per frame.</para>
/// <para>Expected outcome: One overlay for each hex that has anything to show, in cell order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexOverlays
{
    /// <summary>Builds the overlays of a board.</summary>
    /// <remarks>
    /// <para>Purpose: A hex is crowded when it has a unit or an airport or seaport glyph, as in the reference, even while inspection hides the glyphs.</para>
    /// <para>When to use: When a view arrives or the layers change.</para>
    /// <para>Expected outcome: The overlays, with the codes only while T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The map, state, viewer and codes.</param>
    /// <param name="board">The board, for its units and glyphs.</param>
    /// <param name="layers">The layers that are on.</param>
    public static ImmutableArray<HexOverlay> Of(HexTooltipContext context, MapBoard board, InspectionLayers layers)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(board);
        HashSet<HexCell> glyphs = [.. InfraMarks.Strategic(board).Select(infra => infra.Cell)];
        ImmutableArray<HexOverlay>.Builder overlays = ImmutableArray.CreateBuilder<HexOverlay>();
        foreach (HexCell cell in context.Map.Hexes.Keys.Order())
        {
            bool crowded = board.PileAt(cell) is not null || glyphs.Contains(cell);
            ImmutableArray<TipIcon> icons = HexIconLines.Of(context, cell, layers);
            string? code = layers.CodesShown && context.Codes.TryGetValue(cell, out string? found) ? found : null;
            ProductionLabel? label = ProductionLabels.Of(context, cell, layers, crowded);
            if (!icons.IsEmpty || code is not null || label is not null)
            {
                overlays.Add(new HexOverlay(cell, icons, code, label, crowded));
            }
        }

        return overlays.ToImmutable();
    }
}
