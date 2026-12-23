using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Messages;

/// <summary>Tells when the player's planning closes the commanders' message window and the map toast.</summary>
/// <remarks>
/// <para>Purpose: The reference hides both when the selected units change, when the build popup opens, when ranged, air or missile aiming begins and when a battle opens. This remembers the last look and says which look is new.</para>
/// <para>When to use: One for a match, asked each frame.</para>
/// <para>Expected outcome: True once for each of the four changes, and false while nothing changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageWindowTriggers
{
    private ImmutableArray<UnitId> _selection = [];

    private bool _aiming;

    private bool _popup;

    private bool _battle;

    /// <summary>Takes a look at the planning state.</summary>
    /// <remarks>
    /// <para>Purpose: A selection of other units, an aim that begins, a popup that opens or a battle that opens is a change. Clearing the selection, ending an aim, closing a popup or leaving a battle is not.</para>
    /// <para>When to use: Each frame, with the state now.</para>
    /// <para>Expected outcome: True when the window and the toast should close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="selection">The selected units, or the default array for none.</param>
    /// <param name="aim">The aim in hand.</param>
    /// <param name="popupOpen">Whether the build popup, the hire panel or another popup is open.</param>
    /// <param name="inBattle">Whether a battle is on offer or on screen.</param>
    public bool Observe(ImmutableArray<UnitId> selection, AimMode aim, bool popupOpen, bool inBattle)
    {
        ImmutableArray<UnitId> units = selection.IsDefault ? [] : selection;
        bool changed = (units.Length > 0 && !units.SequenceEqual(_selection))
            || (aim != AimMode.None && !_aiming)
            || (popupOpen && !_popup)
            || (inBattle && !_battle);
        _selection = units;
        _aiming = aim != AimMode.None;
        _popup = popupOpen;
        _battle = inBattle;
        return changed;
    }
}
