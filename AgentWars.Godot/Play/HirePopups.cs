using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Build;

namespace AgentWars.Godot.Play;

/// <summary>Holds what the build host needs to know about hiring.</summary>
/// <remarks>
/// <para>Purpose: Keeps the hexes where the seat can hire, the viewer's perspective that every hire answer is read through, and the tab that a popup with both Build and Hire last showed. The build host asks it for a panel model whenever it draws a popup.</para>
/// <para>When to use: The build host owns one and calls <see cref="Use"/> with every new view.</para>
/// <para>Expected outcome: Hexes and panel models that follow the latest view. A seat that is out, or an observer, has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HirePopups
{
    /// <summary>The map.</summary>
    private GameMap? _map;

    /// <summary>The seat's planning state.</summary>
    private MatchState? _state;

    /// <summary>What the seat knows.</summary>
    private SeatPerspective? _perspective;

    /// <summary>The hexes where the seat can hire or has an order.</summary>
    public ImmutableHashSet<HexCell> Hexes { get; private set; } = [];

    /// <summary>The tab of the popup of a hex that builds and hires.</summary>
    public BuildPopupTabMemory Tabs { get; } = new();

    /// <summary>Reads a new view.</summary>
    /// <remarks>
    /// <para>Purpose: The list of hire hexes and the perspective belong to one view.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: <see cref="Hexes"/> is current. An observer has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    public void Use(GameMap map, MatchState state, SeatId? viewer)
    {
        _map = map;
        _state = state;
        _perspective = viewer is { } seat && state.Seats.Any(candidate => candidate.Id == seat) ? SeatPerspective.For(map, state, seat) : null;
        Hexes = _perspective is null ? [] : HireEntries.Of(map, state, _perspective);
    }

    /// <summary>Makes the panel model of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the hex through the viewer's perspective.</para>
    /// <para>When to use: When a popup is drawn.</para>
    /// <para>Expected outcome: The model, or null when there is no seat or the hex is off the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="code">The hex's code, or null.</param>
    /// <param name="naming">The line that names the place, or null.</param>
    public HirePanelModel? Panel(HexCell cell, string? code, string? naming) =>
        _map is null || _state is null || _perspective is null ? null : HirePanelModel.Create(_map, _state, _perspective, cell, code, naming);

    /// <summary>Makes the popup of a hex that only hires.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that the seat cannot build on opens the hire panel alone, with no tabs.</para>
    /// <para>When to use: When a Hire marker is pressed, when a list opens a hire-only hex, and when a view arrives while its popup is open.</para>
    /// <para>Expected outcome: A popup that shows the panel, or the failure note when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hire">The panel's model, or null.</param>
    /// <param name="close">What to do when the popup asks to close.</param>
    /// <param name="edit">What to do with each hire edit.</param>
    public static Chrome.HirePopup Alone(HirePanelModel? hire, Action close, Action<AgentWars.Core.Edits.SeatEdit?> edit)
    {
        var popup = new Chrome.HirePopup(hire);
        popup.CloseRequested += close;
        popup.EditMade += edit;
        return popup;
    }
}
