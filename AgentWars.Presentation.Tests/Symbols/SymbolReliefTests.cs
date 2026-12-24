using AgentWars.Presentation.Symbols;
using NetTopologySuite.Geometries;

namespace AgentWars.Presentation.Tests.Symbols;

/// <summary>Tests the raised meshes of the symbols.</summary>
/// <remarks>
/// <para>Purpose: The top face must cover the filled region, wind for a front face and come last, the sides must follow the rings, and a mirrored mesh must keep the light where it is.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="output">The test output, which gets each symbol's triangle count.</param>
public sealed class SymbolReliefTests(ITestOutputHelper output)
{
    /// <summary>The number of triangles that a mesh has in its top face.</summary>
    /// <remarks>
    /// <para>Purpose: The top face is the triangles with shade 1.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The first index of the top face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    private static int FirstTopIndex(SymbolMeshData mesh)
    {
        for (int index = 0; index < mesh.Indices.Length; index++)
        {
            if (mesh.Shades[mesh.Indices[index]] >= 1.0)
            {
                return index;
            }
        }

        return mesh.Indices.Length;
    }

    /// <summary>The top face's area equals the region's area.</summary>
    /// <remarks>
    /// <para>Purpose: The triangles must cover the whole region and nothing else, scaled to the coin's units.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal within 1e-6 relative, with every top triangle wound for a front face.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTopFaceCoversTheRegionAndWindsForAFrontFace()
    {
        foreach (string name in UnitSymbols.Names)
        {
            SymbolOutline outline = UnitSymbols.Outline(name);
            SymbolMeshData mesh = UnitSymbols.Mesh(name, false);
            double regionArea = SymbolRegion.Filled(outline).Area * Math.Pow(SymbolRelief.Size, 2) / (outline.ViewBox.Width * outline.ViewBox.Height);
            double area = 0.0;
            for (int index = FirstTopIndex(mesh); index < mesh.Indices.Length; index += 3)
            {
                var a = mesh.Positions[mesh.Indices[index]];
                var b = mesh.Positions[mesh.Indices[index + 1]];
                var c = mesh.Positions[mesh.Indices[index + 2]];
                double turn = SymbolRelief.Turn((a.X, a.Z), (b.X, b.Z), (c.X, c.Z));
                Assert.True(turn > 0.0, $"{name}: a top triangle is wound the wrong way.");
                Assert.Equal(SymbolRelief.Height, a.Y, 9);
                area += turn / 2.0;
            }

            Assert.Equal(regionArea, area, regionArea * 1e-6);
        }
    }

    /// <summary>The sides follow the rings and the top comes last.</summary>
    /// <remarks>
    /// <para>Purpose: One quad for each ring segment, shades in range, every vertex inside the square widened by the sweep, and a triangle budget that the client can draw.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The counts and ranges hold, and each symbol has at most 3,000 triangles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSidesFollowTheRingsAndTheTopComesLast()
    {
        foreach (string name in UnitSymbols.Names)
        {
            SymbolOutline outline = UnitSymbols.Outline(name);
            SymbolMeshData mesh = UnitSymbols.Mesh(name, false);
            int segments = 0;
            Geometry region = SymbolRegion.Filled(outline);
            for (int part = 0; part < region.NumGeometries; part++)
            {
                var polygon = (Polygon)region.GetGeometryN(part);
                segments += polygon.ExteriorRing.NumPoints - 1;
                for (int hole = 0; hole < polygon.NumInteriorRings; hole++)
                {
                    segments += polygon.GetInteriorRingN(hole).NumPoints - 1;
                }
            }

            int topStart = FirstTopIndex(mesh);
            Assert.Equal(segments * 6, topStart);
            Assert.All(mesh.Indices.Skip(topStart), index => Assert.Equal(1.0, mesh.Shades[index]));
            Assert.All(mesh.Indices.Take(topStart), index => Assert.InRange(mesh.Shades[index], SymbolRelief.SideBase, SymbolRelief.SideBase + SymbolRelief.SideLight + 1e-9));
            double limit = (SymbolRelief.Size / 2.0) + 1e-9;
            Assert.All(mesh.Positions, point =>
            {
                Assert.InRange(point.X, -limit, limit);
                Assert.InRange(point.Z, -limit, limit + SymbolRelief.Sweep);
                Assert.InRange(point.Y, SymbolRelief.BottomHeight, SymbolRelief.Height);
            });
            int triangles = mesh.Indices.Length / 3;
            output.WriteLine($"{name}: {triangles} triangles, {mesh.Positions.Length} vertices.");
            Assert.True(triangles <= 3000, $"{name} has {triangles} triangles.");
        }
    }

    /// <summary>A mirrored mesh is the plain one turned over, with the light left where it is.</summary>
    /// <remarks>
    /// <para>Purpose: The top face's positions have X negated, its triangles wind for a front face, and a side that faces the light has the same shade in both, so AI and human symbols are lit from the same side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMirroredMeshKeepsTheLight()
    {
        SymbolMeshData plain = UnitSymbols.Mesh("armor", false);
        SymbolMeshData mirrored = UnitSymbols.Mesh("armor", true);
        HashSet<(long, long)> Tops(SymbolMeshData mesh, double sign)
        {
            HashSet<(long, long)> set = [];
            for (int index = FirstTopIndex(mesh); index < mesh.Indices.Length; index++)
            {
                var point = mesh.Positions[mesh.Indices[index]];
                set.Add(((long)Math.Round(sign * point.X * 1e5), (long)Math.Round(point.Z * 1e5)));
            }

            return set;
        }

        Assert.Equal(Tops(plain, 1.0).Count, Tops(mirrored, 1.0).Count);
        var plainCorners = Tops(plain, -1.0);
        var mirroredCorners = Tops(mirrored, 1.0);
        Assert.True(plainCorners.Intersect(mirroredCorners).Count() > plainCorners.Count * 0.95);
        for (int index = FirstTopIndex(mirrored); index < mirrored.Indices.Length; index += 3)
        {
            var a = mirrored.Positions[mirrored.Indices[index]];
            var b = mirrored.Positions[mirrored.Indices[index + 1]];
            var c = mirrored.Positions[mirrored.Indices[index + 2]];
            Assert.True(SymbolRelief.Turn((a.X, a.Z), (b.X, b.Z), (c.X, c.Z)) > 0.0);
        }

        double Lightest(SymbolMeshData mesh) => mesh.Shades.Max(shade => shade < 1.0 ? shade : 0.0);
        Assert.Equal(Lightest(plain), Lightest(mirrored), 3);
        Assert.True(Lightest(mirrored) > SymbolRelief.SideBase + (SymbolRelief.SideLight * 0.66));
    }

    /// <summary>The same input gives the same output.</summary>
    /// <remarks>
    /// <para>Purpose: A mesh that changed between builds would flicker between the two builds of the client.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal meshes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBuildIsDeterministic()
    {
        SymbolOutline outline = UnitSymbols.Outline("air");
        SymbolMeshData first = SymbolRelief.Build(outline, false);
        SymbolMeshData second = SymbolRelief.Build(outline, false);
        Assert.Equal(first.Positions, second.Positions);
        Assert.Equal(first.Indices, second.Indices);
        Assert.Same(UnitSymbols.Mesh("air", false), UnitSymbols.Mesh("air", false));
    }
}
