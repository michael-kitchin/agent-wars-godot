using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Play;

/// <summary>Sets the build markers from the seat's state, the zoom and the dice chips.</summary>
/// <remarks>
/// <para>Purpose: Markers show from a zoom, never while dice chips show, and carry the selection. This keeps that apart from the popups of <see cref="BuildHost"/>.</para>
/// <para>When to use: The build host makes one and calls <see cref="Refresh"/> whenever what shows may have changed.</para>
/// <para>Expected outcome: The marker layer and <see cref="Covered"/> are current.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="markers">The marker layer.</param>
/// <param name="chipsShowing">Whether dice chips show.</param>
internal sealed class BuildMarkerFeed(BuildMarkerLayer markers, Func<bool> chipsShowing)
{
    /// <summary>Where the camera is, as a distance and the distance of the opening view.</summary>
    private Func<(double Distance, double Opening)>? _camera;

    /// <summary>The last state of the markers' visibility.</summary>
    private bool _hidden = true;

    /// <summary>The hexes whose production text a marker replaces.</summary>
    /// <remarks>
    /// <para>Purpose: The map hides the text under a marker.</para>
    /// <para>When to use: By the chrome after each refresh.</para>
    /// <para>Expected outcome: The hexes of the shown markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> Covered { get; private set; } = new HashSet<HexCell>();

    /// <summary>Tells the feed where the camera is.</summary>
    /// <remarks>
    /// <para>Purpose: Markers show from a zoom.</para>
    /// <para>When to use: Once, after the map is built.</para>
    /// <para>Expected outcome: Refreshes can run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="camera">The camera's distance and the opening distance.</param>
    public void Attach(Func<(double Distance, double Opening)> camera) => _camera = camera;

    /// <summary>Sets the markers.</summary>
    /// <remarks>
    /// <para>Purpose: A frame sets them only when their visibility changed, and a change of what shows sets them at once.</para>
    /// <para>When to use: Each frame, and by every change of the selection, the view or the popup.</para>
    /// <para>Expected outcome: The marker layer and <see cref="Covered"/> match the state. Nothing happens before a view and a camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's view of the map, or null before the first view.</param>
    /// <param name="board">The board, or null before the first view.</param>
    /// <param name="selected">The selected hexes.</param>
    /// <param name="hires">The hexes where the seat can hire.</param>
    /// <param name="force">Whether to set them even when the visibility did not change.</param>
    public void Refresh(HexTooltipContext? context, MapBoard? board, IEnumerable<HexCell> selected, IReadOnlySet<HexCell> hires, bool force)
    {
        if (context is null || board is null || _camera is null)
        {
            return;
        }

        (double distance, double opening) = _camera();
        bool hidden = !BattleMarkers.ZoomShown(distance, opening) || chipsShowing();
        if (!force && hidden == _hidden)
        {
            return;
        }

        _hidden = hidden;
        ImmutableArray<BuildMarker> shown = BuildMarkers.Of(context, board, selected.ToHashSet(), hidden, hires);
        markers.SetMarkers(shown);
        Covered = new HashSet<HexCell>(shown.Select(marker => marker.Cell));
    }
}
