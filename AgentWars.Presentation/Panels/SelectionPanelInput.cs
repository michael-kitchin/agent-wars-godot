using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Panels;

/// <summary>The facts that decide what the selection panel shows.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="SelectionPanelModel.Create"/>.</para>
/// <para>When to use: Built by the panel each time the selection, the view, the drafts or the aim change.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SelectionPanelInput
{
    /// <summary>The map.</summary>
    /// <remarks>
    /// <para>Purpose: Hex codes, terrain and homes.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required GameMap Map { get; init; }

    /// <summary>The view on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Seats, own orders and units.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The seat's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchView View { get; init; }

    /// <summary>The board of that view.</summary>
    /// <remarks>
    /// <para>Purpose: Units by hex.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapBoard Board { get; init; }

    /// <summary>The selection.</summary>
    /// <remarks>
    /// <para>Purpose: The units to list.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: This seat's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitSelection Selection { get; init; }

    /// <summary>The drafts of this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The orders of the listed units.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The client's drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OrderDrafts Drafts { get; init; }

    /// <summary>The aim that is on.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the hint and presses the aim button.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: None by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AimMode Aim { get; init; } = AimMode.None;

    /// <summary>Whether a playback runs.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the hint and hides Dismiss.</para>
    /// <para>When to use: While a playback runs.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaybackRunning { get; init; }

    /// <summary>The unit whose Dismiss waits for a confirmation, if any.</summary>
    /// <remarks>
    /// <para>Purpose: Switches that row to Cancel and Confirm.</para>
    /// <para>When to use: After Dismiss was pressed.</para>
    /// <para>Expected outcome: A unit of the selection, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? DismissPending { get; init; }

    /// <summary>The hex that an observer picked, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher selects no unit, so the panel describes this hex alone, as the reference's observed hex panel does.</para>
    /// <para>When to use: Set from the map input's picked hex.</para>
    /// <para>Expected outcome: Read only while the board is observing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? ObservedHex { get; init; }

    /// <summary>The facts that hex tooltips read.</summary>
    /// <remarks>
    /// <para>Purpose: Names the place and fills the weather, tech and production chips from the same sources as the hex tooltip.</para>
    /// <para>When to use: Give it whenever a panel is drawn.</para>
    /// <para>Expected outcome: Without it the panel shows the code, terrain and home chips only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Tooltips.HexTooltipContext? Context { get; init; }
}
