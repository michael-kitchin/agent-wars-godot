namespace AgentWars.Presentation.Panels;

/// <summary>Where a row of the selection panel stands in the Dismiss flow.</summary>
/// <remarks>
/// <para>Purpose: A mercenary has Dismiss, which switches the row to Cancel and Confirm.</para>
/// <para>When to use: Read from <see cref="SelectionPanelRow.Dismiss"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DismissStep
{
    /// <summary>No Dismiss: a regular unit, another seat's unit, or a playback is running.</summary>
    /// <remarks>
    /// <para>Purpose: Dismiss never shows for those.</para>
    /// <para>When to use: For such a row.</para>
    /// <para>Expected outcome: No control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>The row shows Dismiss.</summary>
    /// <remarks>
    /// <para>Purpose: A mercenary of this seat that can be dismissed.</para>
    /// <para>When to use: For such a row.</para>
    /// <para>Expected outcome: A Dismiss control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Available,

    /// <summary>The row shows Cancel and Confirm.</summary>
    /// <remarks>
    /// <para>Purpose: Dismiss was pressed and waits for a confirmation.</para>
    /// <para>When to use: For the row that is pending.</para>
    /// <para>Expected outcome: Cancel and Confirm controls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Confirming,
}
