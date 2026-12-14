namespace AgentWars.Presentation.Tooltips;

/// <summary>Which of Electron's two timing rules a tip follows.</summary>
/// <remarks>
/// <para>Purpose: Control tips wait one second from arrival on the control. Hex tips wait one second at rest.</para>
/// <para>When to use: Pass to <see cref="TipTiming"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TipKind
{
    /// <summary>A tip on a control.</summary>
    /// <remarks>
    /// <para>Purpose: Moving on the same control does not start the wait again.</para>
    /// <para>When to use: Buttons, boxes, lists and readouts.</para>
    /// <para>Expected outcome: The tip shows one second after the pointer arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Control,

    /// <summary>A tip on a map hex.</summary>
    /// <remarks>
    /// <para>Purpose: Moving more than six pixels before the tip opens starts the wait again.</para>
    /// <para>When to use: Map hexes.</para>
    /// <para>Expected outcome: The tip shows after one second at rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Hex,
}
