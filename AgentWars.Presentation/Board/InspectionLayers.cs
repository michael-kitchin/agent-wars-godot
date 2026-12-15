namespace AgentWars.Presentation.Board;

/// <summary>Which map layers are on, and whether the inspection key is held.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's map modes: the Weather, Tech, Control and Production tabs of the minimap, and the T key that shows the hex codes, the tech icons and every production label while it is held, and hides the terrain's fill.</para>
/// <para>When to use: The match map holds one. The minimap's tabs change the four tabs, and the key sets <see cref="Held"/>.</para>
/// <para>Expected outcome: An immutable value. Only Control is on at the start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Weather">Whether the Weather tab is on.</param>
/// <param name="Tech">Whether the Tech tab is on.</param>
/// <param name="Control">Whether the Control tab is on, which draws the territory borders.</param>
/// <param name="Production">Whether the Production tab is on.</param>
/// <param name="Held">Whether T is held.</param>
public readonly record struct InspectionLayers(bool Weather, bool Tech, bool Control, bool Production, bool Held)
{
    /// <summary>The layers when the client opens: Control alone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens with only the Control tab on.</para>
    /// <para>When to use: At the start of the client.</para>
    /// <para>Expected outcome: Control on, everything else off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static InspectionLayers Default { get; } = new(false, false, true, false, false);

    /// <summary>Tells whether weather icons show.</summary>
    /// <remarks>
    /// <para>Purpose: Weather follows its tab alone. T does not show it.</para>
    /// <para>When to use: When the icons of a hex are chosen.</para>
    /// <para>Expected outcome: True when the Weather tab is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WeatherShown => Weather;

    /// <summary>Tells whether tech icons show.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows them while T is held or the Tech tab is on.</para>
    /// <para>When to use: When the icons of a hex are chosen.</para>
    /// <para>Expected outcome: True when Tech is on or T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TechShown => Tech || Held;

    /// <summary>Tells whether production labels show on every hex.</summary>
    /// <remarks>
    /// <para>Purpose: Without it only the viewer's own hexes show a label.</para>
    /// <para>When to use: When the label of a hex is chosen.</para>
    /// <para>Expected outcome: True when Production is on or T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ProductionShown => Production || Held;

    /// <summary>Tells whether hex codes show.</summary>
    /// <remarks>
    /// <para>Purpose: Codes show only while T is held.</para>
    /// <para>When to use: When the labels of a hex are chosen.</para>
    /// <para>Expected outcome: True while T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CodesShown => Held;

    /// <summary>Tells whether the terrain's fill is hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Holding T hides the fill and leaves the grid.</para>
    /// <para>When to use: When the cell looks are made.</para>
    /// <para>Expected outcome: True while T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FillHidden => Held;
}
