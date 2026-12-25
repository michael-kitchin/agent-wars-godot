using AgentWars.Presentation.Lines;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>The arrays of one tile's ribbons, in the types that the engine's meshes take.</summary>
/// <remarks>
/// <para>Purpose: Turning the flat number arrays of <see cref="LineMeshData"/> into vectors costs time for a long border, and plain vector arrays can be made on a worker. Only <see cref="ToMesh"/>, which talks to the engine, must run on the main thread.</para>
/// <para>When to use: <see cref="From"/> on a worker, <see cref="ToMesh"/> on the main thread.</para>
/// <para>Expected outcome: The vertex place, the distance along the line and the side in UV, and the line's direction in UV2, as <c>ground_line.gdshader</c> reads them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Vertices">The place of each vertex on the ground.</param>
/// <param name="AlongAndSide">The distance along the line in world units, and the side, -1 or 1.</param>
/// <param name="Directions">The line's direction on the ground at each vertex.</param>
/// <param name="Indices">The triangles.</param>
internal sealed record GroundLineArrays(Vector3[] Vertices, Vector2[] AlongAndSide, Vector2[] Directions, int[] Indices)
{
    /// <summary>Converts a tile's ribbon data.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the engine's vector arrays from the flat arrays, with no engine call.</para>
    /// <para>When to use: On a worker, once for each tile and kind.</para>
    /// <para>Expected outcome: Arrays with one entry for each vertex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="data">The ribbon data of a tile.</param>
    public static GroundLineArrays From(LineMeshData data)
    {
        int count = data.Along.Length;
        var vertices = new Vector3[count];
        var alongAndSide = new Vector2[count];
        var directions = new Vector2[count];
        for (int index = 0; index < count; index++)
        {
            vertices[index] = new Vector3(data.Positions[index * 3], data.Positions[(index * 3) + 1], data.Positions[(index * 3) + 2]);
            alongAndSide[index] = new Vector2(data.Along[index], data.Sides[index]);
            directions[index] = new Vector2(data.Directions[index * 2], data.Directions[(index * 2) + 1]);
        }

        return new GroundLineArrays(vertices, alongAndSide, directions, data.Indices);
    }

    /// <summary>Makes the engine's mesh.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the arrays to the engine as one surface.</para>
    /// <para>When to use: On the main thread.</para>
    /// <para>Expected outcome: A mesh of triangles, or null when the tile has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ArrayMesh? ToMesh()
    {
        if (Indices.Length == 0)
        {
            return null;
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = Vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = AlongAndSide;
        arrays[(int)Mesh.ArrayType.TexUV2] = Directions;
        arrays[(int)Mesh.ArrayType.Index] = Indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
