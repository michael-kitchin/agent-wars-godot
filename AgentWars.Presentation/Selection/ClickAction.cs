namespace AgentWars.Presentation.Selection;

/// <summary>What a click on a coin's hex does.</summary>
/// <remarks>
/// <para>Purpose: Ports the single-select policy of the reference: a lone unit is selected after a short delay so a double-click can still use the units selected before, and a pile opens the stack callout.</para>
/// <para>When to use: The result of <see cref="MapGesture.Click"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ClickAction
{
    /// <summary>The click does nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Clicks do nothing while an aim is on or when selection is off.</para>
    /// <para>When to use: Read by the map input.</para>
    /// <para>Expected outcome: No change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Nothing,

    /// <summary>Record the hex only.</summary>
    /// <remarks>
    /// <para>Purpose: A click on bare ground picks the hex without touching the units.</para>
    /// <para>When to use: Read by the map input.</para>
    /// <para>Expected outcome: The selected hex changes, the unit selection stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PickHex,

    /// <summary>Select the hex's only selectable unit after the delay, or at once on a second click.</summary>
    /// <remarks>
    /// <para>Purpose: A plain click on a hex with one stationary selectable unit.</para>
    /// <para>When to use: Read by the map input.</para>
    /// <para>Expected outcome: The unit replaces the selection after <see cref="MapGesture.SingleSelectDelayMs"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SelectSoleUnit,

    /// <summary>Toggle the hex's only selectable unit at once.</summary>
    /// <remarks>
    /// <para>Purpose: Shift-click on a coin whose hex holds exactly one selectable unit.</para>
    /// <para>When to use: Read by the map input.</para>
    /// <para>Expected outcome: The unit is toggled, and a delayed single-select is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ToggleSoleUnit,

    /// <summary>Open the stack callout after the delay.</summary>
    /// <remarks>
    /// <para>Purpose: Any other click on a coin.</para>
    /// <para>When to use: Read by the map input.</para>
    /// <para>Expected outcome: The callout opens after <see cref="MapGesture.SingleSelectDelayMs"/> unless a double-click cancels it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    OpenCallout,
}
