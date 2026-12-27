using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the sample pieces above the ground, as the match draws its pieces.</summary>
/// <remarks>
/// <para>Purpose: Each sample is a <see cref="UnitPiece"/> of the match's own kit, with the symbol of its type, its layers and its count tab. A sample has no stalk, foot or ground shadow, and its symbol is not mirrored. Each is a child of the terrain column it stands on, and its height follows the ground and so changes with the relief.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once, <see cref="Refresh"/> after the relief changes, and <see cref="Update"/> each frame with the camera.</para>
/// <para>Expected outcome: Each piece hovers above the highest ground within its radius and turns with the camera.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TokenLayer
{
    /// <summary>The shared meshes and materials.</summary>
    private UnitPieceKit _kit = new();

    /// <summary>The pieces and their home world positions.</summary>
    private readonly List<(UnitPiece Piece, double X, double Z)> _pieces = [];

    /// <summary>The camera's turn that the pieces face.</summary>
    private double _yaw;

    /// <summary>Makes the pieces of a proof or a battle.</summary>
    /// <remarks>
    /// <para>Purpose: One piece for each sample, with its type's symbol and its count.</para>
    /// <para>When to use: Once, after the terrain is built.</para>
    /// <para>Expected outcome: The pieces are children of the terrain columns, set to the relief.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    /// <param name="samples">The samples.</param>
    /// <param name="colors">The color of each side.</param>
    public void Build(TerrainView terrain, ImmutableArray<SampleCoin> samples, ImmutableArray<RgbColor> colors)
    {
        _kit = new UnitPieceKit(terrain.Weather);
        SurfaceFrame frame = terrain.Ground!.Surface.Frame;
        foreach (SampleCoin sample in samples)
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(sample.Cell));
            RgbColor body = colors[Math.Min(sample.Side, colors.Length - 1)];
            var piece = new UnitPiece(_kit, grounded: false);
            piece.Set(_kit, new PieceLook { Body = body, Trim = PieceColors.Cream, Symbol = UnitPictureNames.Of(sample.Type), Mirror = false, Alpha = 1f, Count = sample.Count, Hired = false }, false);
            piece.Face(_yaw);
            piece.Root.Visible = true;
            terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X)).AddChild(piece.Root);
            _pieces.Add((piece, at.X, at.Z));
        }

        Refresh(terrain.Ground!);
    }

    /// <summary>Sets every piece's height again.</summary>
    /// <remarks>
    /// <para>Purpose: A change of relief moves the ground under the pieces.</para>
    /// <para>When to use: When the relief changes.</para>
    /// <para>Expected outcome: Each piece hovers by <see cref="PieceGeometry.SampleHover"/> over its ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The new ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach ((UnitPiece piece, double x, double z) in _pieces)
        {
            piece.Root.Position = new Vector3((float)x, (float)(ground.HighestWithin(x, z, PieceGeometry.Radius) + PieceGeometry.SampleHover), (float)z);
        }
    }

    /// <summary>Turns the pieces to the camera.</summary>
    /// <param name="yawDegrees">The camera's turn.</param>
    public void Update(double yawDegrees)
    {
        if (yawDegrees == _yaw)
        {
            return;
        }

        _yaw = yawDegrees;
        foreach ((UnitPiece piece, _, _) in _pieces)
        {
            piece.Face(yawDegrees);
        }
    }

    /// <summary>Converts a color of the presentation project to the engine's.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation project has no engine types.</para>
    /// <para>When to use: By the layers.</para>
    /// <para>Expected outcome: The same color with full alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    public static Color ToColor(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);
}
