namespace AgentWars.Presentation.Names;

/// <summary>A cell with a city name, as it stands on the screen.</summary>
/// <remarks>
/// <para>Purpose: What the reference's <c>drawTacticalCityOverlays</c> reads from each cell: the label and where the cell's middle and size are.</para>
/// <para>When to use: One for each explored named cell near the view, from the board and the camera.</para>
/// <para>Expected outcome: Pixels from the view's top left.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The cell's id, which keeps a label with its cell from frame to frame.</param>
/// <param name="Text">The city's label, with ties written as <c>Alpha / Beta</c>.</param>
/// <param name="X">The cell's middle x.</param>
/// <param name="Y">The cell's middle y.</param>
/// <param name="Span">The width of the cell on the screen, which sets the text size.</param>
public readonly record struct CityNameSpot(string Key, string Text, double X, double Y, double Span);
