using Godot;
using HexToy.Logic;

namespace HexToy.Client;

/// <summary>Root node of the toy scene.</summary>
/// <remarks>
/// <para>Purpose: Owns the toy's startup and, later, its current state.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: Logs readiness as the last step of startup.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    /// <summary>Radius of the board, in hexes from the center.</summary>
    private const int BoardRadius = 3;

    /// <summary>Center-to-corner size of one hex, in world units.</summary>
    private const double HexSize = 1.0;

    public override void _Ready()
    {
        var board = HexBoard.CreateHexagon(BoardRadius);
        var layout = new HexLayout(HexSize);
        GetNode<HexBoardView>("HexBoardView").Build(board, layout);

        double extent = board.Hexes.Max(hex =>
        {
            PlanePoint center = layout.CenterOf(hex);
            return Math.Sqrt((center.X * center.X) + (center.Z * center.Z));
        });
        GetNode<CameraRig>("CameraRig").SetBounds(extent);

        // Keep this call last: the load check waits for this line.
        ToyLog.Info("HexToy ready");
    }
}
