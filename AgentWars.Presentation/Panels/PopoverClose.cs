namespace AgentWars.Presentation.Panels;

/// <summary>Says why an anchored popover should close.</summary>
/// <remarks>
/// <para>Purpose: Lets each popover run its own closing side effects while the test of the input is shared.</para>
/// <para>When to use: As the result of <see cref="PopoverClosing.Of"/>.</para>
/// <para>Expected outcome: One of the three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PopoverClose
{
    /// <summary>The input does not close the popover.</summary>
    None,

    /// <summary>Escape was pressed. The caller marks the input handled.</summary>
    Escape,

    /// <summary>The mouse was pressed outside the popover and its anchor.</summary>
    PressOutside,
}
