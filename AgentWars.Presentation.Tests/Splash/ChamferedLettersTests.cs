using System.Collections.Immutable;
using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests the beveled letters' mesh.</summary>
/// <remarks>
/// <para>Purpose: Proves the front face, the bevel's lean, the holes, the winding and the refused shapes.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ChamferedLettersTests
{
    /// <summary>The thickness of the test solids.</summary>
    private const double Depth = 0.5;

    /// <summary>The chamfer of the test solids.</summary>
    private const double Chamfer = 0.1;

    /// <summary>The Z of a normal that leans at 45°.</summary>
    private static readonly double Lean = Math.Sqrt(2.0) / 2.0;

    /// <summary>A square's front face is the square shrunk by the chamfer, and its bevel leans at 45°.</summary>
    /// <remarks>
    /// <para>Purpose: The bevel is as wide and as deep as asked.</para>
    /// <para>When to use: Run after a change to the builder.</para>
    /// <para>Expected outcome: Front corners at 0.1 and 0.9, and every slanted normal at 45°.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASquareHasAShrunkFrontAndABevel()
    {
        LogoMesh mesh = ChamferedLetters.Build([Square(0, 1)], Depth, Chamfer);

        (double X, double Y, double Z)[] front = Facing(mesh, 1.0);
        Assert.Equal([0.1, 0.9], front.Select(vertex => Math.Round(vertex.X, 9)).Distinct().Order());
        Assert.All(front, vertex => Assert.Equal(Depth / 2.0, vertex.Z, 9));
        Assert.Contains(mesh.Normals, normal => Math.Abs(normal.Z - Lean) < 1e-9);
        Assert.All(mesh.Normals, normal => Assert.True(Math.Abs(normal.Z) is < 1e-9 or > 0.999999999 || Math.Abs(normal.Z - Lean) < 1e-9, $"Z {normal.Z}"));
        Assert.All(Facing(mesh, -1.0), vertex => Assert.Equal(-Depth / 2.0, vertex.Z, 9));
        Assert.Equal(Depth / 2.0, mesh.Vertices.Max(vertex => vertex.Z), 9);
        Assert.Equal(-Depth / 2.0, mesh.Vertices.Min(vertex => vertex.Z), 9);
        AssertClockwise(mesh);
        AssertClosed(mesh);
    }

    /// <summary>A hole stays a hole, and a corner that points inward bevels as the others do.</summary>
    /// <remarks>
    /// <para>Purpose: A letter such as A has a counter.</para>
    /// <para>When to use: Run after a change to the region or the bevel.</para>
    /// <para>Expected outcome: No front corner inside the hole, a closed solid and every triangle clockwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHoleStaysOpen()
    {
        LogoMesh mesh = ChamferedLetters.Build([Square(0, 1), Hole(0.35, 0.65)], Depth, Chamfer);

        Assert.All(Facing(mesh, 1.0).Concat(Facing(mesh, -1.0)), vertex => Assert.False(vertex.X is > 0.36 and < 0.64 && vertex.Y is > 0.36 and < 0.64));
        Assert.Contains(Facing(mesh, 1.0), vertex => Math.Abs(vertex.X - 0.25) < 1e-9);
        AssertClockwise(mesh);
        AssertClosed(mesh);
    }

    /// <summary>Two letters side by side each keep their own bevel, whatever order the rings come back in.</summary>
    /// <remarks>
    /// <para>Purpose: The shrinking does not keep the order of the rings.</para>
    /// <para>When to use: Run after a change to the matching.</para>
    /// <para>Expected outcome: A closed solid with both fronts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeparatePartsMatchTheirOwnFronts()
    {
        LogoMesh mesh = ChamferedLetters.Build([Square(2, 3), Square(0, 1), Hole(0.35, 0.65)], Depth, Chamfer);

        Assert.Contains(Facing(mesh, 1.0), vertex => Math.Abs(vertex.X - 2.1) < 1e-9);
        Assert.Contains(Facing(mesh, 1.0), vertex => Math.Abs(vertex.X - 0.1) < 1e-9);
        AssertClockwise(mesh);
        AssertClosed(mesh);
    }

    /// <summary>A sharp notch above a thin base does not cut the shape in two.</summary>
    /// <remarks>
    /// <para>Purpose: The notch of a W reaches down far when it is mitred without a limit.</para>
    /// <para>When to use: Run after a change to the shrinking.</para>
    /// <para>Expected outcome: A closed solid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASharpNotchKeepsItsLetterWhole()
    {
        LogoMesh mesh = ChamferedLetters.Build([[(0, 0), (1, 0), (1, 1), (0.56, 1), (0.5, 0.25), (0.44, 1), (0, 1)]], Depth, Chamfer);

        AssertClockwise(mesh);
        AssertClosed(mesh);
    }

    /// <summary>A chamfer of 0 gives a plain prism.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the solid apart from its bevel.</para>
    /// <para>When to use: Run after a change to the builder.</para>
    /// <para>Expected outcome: Only front, back and upright faces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChamferOfZeroGivesAPrism()
    {
        LogoMesh mesh = ChamferedLetters.Build([Square(0, 1)], Depth, 0.0);

        Assert.All(mesh.Normals, normal => Assert.True(Math.Abs(normal.Z) is < 1e-9 or > 0.999999999));
        Assert.All(mesh.Vertices, vertex => Assert.Equal(Depth / 2.0, Math.Abs(vertex.Z), 9));
        AssertClockwise(mesh);
        AssertClosed(mesh);
    }

    /// <summary>A chamfer that a stroke cannot hold is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A broken mesh is worse than a flat one, so the caller falls back.</para>
    /// <para>When to use: Run after a change to the checks.</para>
    /// <para>Expected outcome: An invalid operation exception, for a shape that vanishes and for one that loses only a thin arm.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrokeThinnerThanTwiceTheChamferIsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => ChamferedLetters.Build([Square(0, 1)], 1.0, 0.6));
        Assert.Throws<InvalidOperationException>(() => ChamferedLetters.Build([[(0, 0), (3, 0), (3, 0.05), (1, 0.05), (1, 1), (0, 1)]], Depth, Chamfer));
    }

    /// <summary>Sizes that make no solid are refused.</summary>
    /// <remarks>
    /// <para>Purpose: The bevel must leave a wall.</para>
    /// <para>When to use: Run after a change to the checks.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="depth">The thickness.</param>
    /// <param name="chamfer">The chamfer.</param>
    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, -0.1)]
    [InlineData(0.1, 0.1)]
    public void SizesThatMakeNoSolidAreRefused(double depth, double chamfer) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ChamferedLetters.Build([Square(0, 1)], depth, chamfer));

    /// <summary>Makes a square.</summary>
    /// <remarks>
    /// <para>Purpose: The tests' shape.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Four corners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The low corner's X and, when below 2, its Y.</param>
    /// <param name="to">The high corner's.</param>
    /// <returns>The ring.</returns>
    private static ImmutableArray<(double X, double Y)> Square(double from, double to)
    {
        double low = from >= 2 ? 0 : from;
        double high = from >= 2 ? to - from : to;
        return [(from, low), (to, low), (to, high), (from, high)];
    }

    /// <summary>Makes a square wound the other way, which cuts a hole.</summary>
    /// <remarks>
    /// <para>Purpose: A font winds a counter against its letter.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Four corners, clockwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The low corner's X and Y.</param>
    /// <param name="to">The high corner's.</param>
    /// <returns>The ring.</returns>
    private static ImmutableArray<(double X, double Y)> Hole(double from, double to) => [.. Square(from, to).Reverse()];

    /// <summary>Gets the corners of the faces that look straight along Z.</summary>
    /// <remarks>
    /// <para>Purpose: The front and back faces.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The corners whose normal has that Z.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    /// <param name="z">1 for the front, -1 for the back.</param>
    /// <returns>The corners.</returns>
    private static (double X, double Y, double Z)[] Facing(LogoMesh mesh, double z) =>
        [.. mesh.Vertices.Where((_, index) => Math.Abs(mesh.Normals[index].Z - z) < 1e-9)];

    /// <summary>Asserts that every triangle is clockwise seen from the side its normal points to.</summary>
    /// <remarks>
    /// <para>Purpose: Godot draws clockwise faces.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Each cross product points against its normal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    private static void AssertClockwise(LogoMesh mesh)
    {
        for (int at = 0; at < mesh.Indices.Length; at += 3)
        {
            (double X, double Y, double Z) a = mesh.Vertices[mesh.Indices[at]];
            (double X, double Y, double Z) b = mesh.Vertices[mesh.Indices[at + 1]];
            (double X, double Y, double Z) c = mesh.Vertices[mesh.Indices[at + 2]];
            (double X, double Y, double Z) n = mesh.Normals[mesh.Indices[at]];
            double x = ((b.Y - a.Y) * (c.Z - a.Z)) - ((b.Z - a.Z) * (c.Y - a.Y));
            double y = ((b.Z - a.Z) * (c.X - a.X)) - ((b.X - a.X) * (c.Z - a.Z));
            double z = ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));

            Assert.True((x * n.X) + (y * n.Y) + (z * n.Z) < 0.0, $"Triangle at index {at}");
        }
    }

    /// <summary>Asserts that the solid has no hole in its surface.</summary>
    /// <remarks>
    /// <para>Purpose: In a closed surface every edge is walked once each way.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Each directed edge has its reverse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    private static void AssertClosed(LogoMesh mesh)
    {
        var edges = new Dictionary<(string From, string To), int>();
        string Key(int index) => FormattableString.Invariant($"{mesh.Vertices[index].X:F6},{mesh.Vertices[index].Y:F6},{mesh.Vertices[index].Z:F6}");
        for (int at = 0; at < mesh.Indices.Length; at += 3)
        {
            for (int side = 0; side < 3; side++)
            {
                (string From, string To) edge = (Key(mesh.Indices[at + side]), Key(mesh.Indices[at + ((side + 1) % 3)]));
                edges[edge] = edges.GetValueOrDefault(edge) + 1;
            }
        }

        Assert.All(edges, pair => Assert.Equal(pair.Value, edges.GetValueOrDefault((pair.Key.To, pair.Key.From))));
    }
}
