namespace AgentWars.Presentation.Surface;

/// <summary>The solid of one piece in the world, as far as a press cares.</summary>
/// <remarks>
/// <para>Purpose: A piece is hit on what is drawn, its stack and its tabs, not within a radius of a point.</para>
/// <para>When to use: Given to <see cref="PiecePick"/>. Its seven values are required properties, so that it keeps to the limit on positional parameters.</para>
/// <para>Expected outcome: A plain value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct PieceShape
{
    /// <summary>The world X of the middle of the underside.</summary>
    public required double X { get; init; }

    /// <summary>The height of the underside.</summary>
    public required double Y { get; init; }

    /// <summary>The world Z of the middle of the underside.</summary>
    public required double Z { get; init; }

    /// <summary>The layers of the stack.</summary>
    public required int Layers { get; init; }

    /// <summary>The piece's turn, which its tabs follow, in degrees.</summary>
    public required double YawDegrees { get; init; }

    /// <summary>Whether the count tab shows.</summary>
    public required bool CountTab { get; init; }

    /// <summary>How many marker tabs show.</summary>
    public required int MarkerTabs { get; init; }

    /// <summary>How much the piece is grown about its underside (<see cref="PieceGeometry.ScaleAt"/>), 1 when it is drawn at its own size or when no scale was given.</summary>
    public double Scale
    {
        get => _scale > 0.0 ? _scale : 1.0;
        init => _scale = value;
    }

    /// <summary>The given scale, or 0 when none was given.</summary>
    private readonly double _scale;
}
