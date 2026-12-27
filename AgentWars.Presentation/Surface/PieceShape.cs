namespace AgentWars.Presentation.Surface;

/// <summary>The solid of one piece in the world, as far as a press cares.</summary>
/// <remarks>
/// <para>Purpose: A piece is hit on what is drawn, its stack and its tabs, not within a radius of a point.</para>
/// <para>When to use: Given to <see cref="PiecePick"/>.</para>
/// <para>Expected outcome: A plain value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The world X of the middle of the underside.</param>
/// <param name="Y">The height of the underside.</param>
/// <param name="Z">The world Z of the middle of the underside.</param>
/// <param name="Layers">The layers of the stack.</param>
/// <param name="YawDegrees">The piece's turn, which its tabs follow.</param>
/// <param name="CountTab">Whether the count tab shows.</param>
/// <param name="MarkerTabs">How many marker tabs show.</param>
public readonly record struct PieceShape(double X, double Y, double Z, int Layers, double YawDegrees, bool CountTab, int MarkerTabs);
