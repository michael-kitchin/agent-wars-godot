using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Play;

/// <summary>Sets the build markers from the seat's state and the dice chips.</summary>
/// <remarks>
/// <para>Purpose: Markers carry the selection and take no presses while dice chips show. This keeps that apart from the popups of <see cref="BuildHost"/>.</para>
/// <para>When to use: The build host makes one and calls <see cref="Refresh"/> whenever what shows may have changed.</para>
/// <para>Expected outcome: The marker layer is current.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="markers">The marker layer.</param>
/// <param name="chipsShowing">Whether dice chips show.</param>
internal sealed class BuildMarkerFeed(BuildMarkerLayer markers, Func<bool> chipsShowing)
{
    /// <summary>Whether the chips showed at the last refresh.</summary>
    private bool _chips;

    /// <summary>Sets the markers.</summary>
    /// <remarks>
    /// <para>Purpose: A frame sets them only when the chips came or went, and a change of what shows sets them at once.</para>
    /// <para>When to use: Each frame, and by every change of the selection, the view or the popup.</para>
    /// <para>Expected outcome: The marker layer matches the state. Nothing happens before a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's view of the map, or null before the first view.</param>
    /// <param name="board">The board, or null before the first view.</param>
    /// <param name="selected">The selected hexes.</param>
    /// <param name="hires">The hexes where the seat can hire.</param>
    /// <param name="force">Whether to set them even when the chips did not change.</param>
    public void Refresh(HexTooltipContext? context, MapBoard? board, IEnumerable<HexCell> selected, IReadOnlySet<HexCell> hires, bool force)
    {
        if (context is null || board is null)
        {
            return;
        }

        bool chips = chipsShowing();
        if (!force && chips == _chips)
        {
            return;
        }

        _chips = chips;
        markers.SetMarkers(BuildMarkers.Of(context, selected.ToHashSet(), hires), !chips);
    }
}
