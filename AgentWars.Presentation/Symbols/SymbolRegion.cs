using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;
using NetTopologySuite.Operation.Polygonize;
using NetTopologySuite.Operation.Union;

namespace AgentWars.Presentation.Symbols;

/// <summary>The area that a symbol's contours fill.</summary>
/// <remarks>
/// <para>Purpose: Works out the region that SVG's nonzero rule fills, exactly, including overlaps (the mixed symbol's bars), holes (a contour wound the other way) and islands inside holes. The contours are noded together, cut into faces, and each face is kept when the winding number of its interior point over the original contours is not 0.</para>
/// <para>When to use: By <see cref="SymbolRelief"/> and the tests.</para>
/// <para>Expected outcome: A polygon or a multipolygon.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SymbolRegion
{
    /// <summary>Gives the filled region of an outline.</summary>
    /// <remarks>
    /// <para>Purpose: The one entry point.</para>
    /// <para>When to use: Once for each symbol and direction.</para>
    /// <para>Expected outcome: The region, in the file's coordinates. An empty polygon when nothing is filled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The outline.</param>
    public static Geometry Filled(SymbolOutline outline)
    {
        GeometryFactory factory = NetTopologySuite.NtsGeometryServices.Instance.CreateGeometryFactory();
        LineString[] lines =
        [
            .. outline.Contours.Select(contour => factory.CreateLineString([.. contour.Select(point => new Coordinate(point.X, point.Y)), new Coordinate(contour[0].X, contour[0].Y)])),
        ];
        Geometry noded = UnaryUnionOp.Union((Geometry)factory.CreateMultiLineString(lines));
        var polygonizer = new Polygonizer();
        polygonizer.Add(noded);
        var kept = new List<Geometry>();
        foreach (Polygon face in polygonizer.GetPolygons())
        {
            Coordinate inside = InteriorPoint.GetInteriorCoord(face);
            if (SymbolWinding.WindingNumber(outline.Contours, inside.X, inside.Y) != 0)
            {
                kept.Add(face);
            }
        }

        return kept.Count == 0 ? factory.CreatePolygon() : UnaryUnionOp.Union((IEnumerable<Geometry>)kept);
    }
}
