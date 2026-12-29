using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The sizes and the stone color of the fortification walls.</summary>
/// <remarks>
/// <para>Purpose: Every number of the walls, in one place. Heights and widths are multiples of the piece radius, and arms are shares of a hex edge, so both maps draw the same wall.</para>
/// <para>When to use: By <see cref="FortificationWalls"/> and by what draws a wall.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WallDimensions
{
    /// <summary>The height above the terrain of a bastion at levels 1 and 2.</summary>
    public const double LowBastionHeight = 0.24 * PieceGeometry.Radius;

    /// <summary>The width of a bastion at levels 1 and 2.</summary>
    public const double LowBastionWidth = 0.20 * PieceGeometry.Radius;

    /// <summary>The length of each arm of a low bastion, as a share of its edge of the wall line.</summary>
    public const double LowArm = 0.15;

    /// <summary>The height above the terrain of a bastion at levels 3 and 4.</summary>
    public const double TallBastionHeight = 0.46 * PieceGeometry.Radius;

    /// <summary>The width of a bastion at levels 3 and 4.</summary>
    public const double TallBastionWidth = 0.32 * PieceGeometry.Radius;

    /// <summary>The length of each arm of a tall bastion, as a share of its edge of the wall line.</summary>
    public const double TallArm = 0.19;

    /// <summary>The height of the curtain wall at levels 2 and 3.</summary>
    public const double LowCurtainHeight = 0.15 * PieceGeometry.Radius;

    /// <summary>The height of the curtain wall at level 4.</summary>
    public const double TallCurtainHeight = 0.34 * PieceGeometry.Radius;

    /// <summary>The width of the curtain wall.</summary>
    public const double CurtainWidth = 0.10 * PieceGeometry.Radius;

    /// <summary>The size of the wall line against the hex outline, so that the hex's border shows outside the wall.</summary>
    public const double WallLine = 0.90;

    /// <summary>How far a wall reaches below the terrain, so that no gap shows under it on a slope.</summary>
    public const double Sink = 0.10 * PieceGeometry.Radius;

    /// <summary>The number of even steps along each straight run at which the terrain's height is read.</summary>
    public const int SamplesPerEdge = 8;

    /// <summary>The stone gray of every vertical face, so that a wall reads as masonry. The tops take the controller's color.</summary>
    public static readonly RgbColor SideColor = new(0x8E, 0x8A, 0x83);
}
