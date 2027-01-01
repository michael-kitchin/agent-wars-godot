using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Stands a group's terrain models on the ground.</summary>
/// <remarks>
/// <para>Purpose: Turns each spot into an instance's color and transform, and gives the group the custom box that the engine cannot work out for itself.</para>
/// <para>When to use: By <see cref="HintLayer"/>, after a group is made and for every group when the relief changes.</para>
/// <para>Expected outcome: Each instance stands at its spot's ground height, and the node's box holds them all.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HintGroupPlacer
{
    /// <summary>Stands one group's models on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the relief change and the rebuild of one group, so a turn that changes a few hexes does not move every model of the map again.</para>
    /// <para>When to use: After a group is made, and for every group when the relief changes.</para>
    /// <para>Expected outcome: Every instance stands on the ground, and a spot that starts at the lowest ground under it keeps its roof at its height over its middle (<see cref="SlopedBase"/>).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The group's node.</param>
    /// <param name="kind">The group's kind.</param>
    /// <param name="spots">The group's visible spots, in instance order.</param>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="blockWidth">The width of a block in world units, for the blocks.</param>
    public static void Place(MultiMeshInstance3D node, HintKind kind, ImmutableArray<HintSpot> spots, DrawnGround ground, float blockWidth)
    {
        float minX = float.MaxValue;
        float minY = float.MaxValue;
        float minZ = float.MaxValue;
        float maxX = float.MinValue;
        float maxY = float.MinValue;
        float maxZ = float.MinValue;
        for (int index = 0; index < spots.Length; index++)
        {
            HintSpot spot = spots[index];
            (double low, double height) = SlopedBase.Of(ground, spot, blockWidth);
            var origin = new Vector3((float)spot.Point.X, (float)low, (float)spot.Point.Z);
            node.Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity.Rotated(Vector3.Up, (float)spot.Yaw).ScaledLocal(kind is HintKind.Block or HintKind.Rubble ? new Vector3(blockWidth * (float)(spot.Width * spot.StretchX), (float)height, blockWidth * (float)(spot.Width * spot.StretchZ)) : new Vector3((float)spot.Scale, (float)height, (float)spot.Scale)), origin));
            // A block or a heap can be wider than it is high, as in a battle, so its turned footprint's half diagonal bounds it too.
            float tall = (float)height;
            float reach = kind is HintKind.Block or HintKind.Rubble ? Math.Max(tall, blockWidth * (float)spot.Width * 0.71f) : Math.Max(tall, (float)spot.Scale);
            minX = Math.Min(minX, origin.X - reach);
            minY = Math.Min(minY, origin.Y);
            minZ = Math.Min(minZ, origin.Z - reach);
            maxX = Math.Max(maxX, origin.X + reach);
            maxY = Math.Max(maxY, origin.Y + reach);
            maxZ = Math.Max(maxZ, origin.Z + reach);
        }

        node.CustomAabb = new Aabb(new Vector3(minX - 1f, minY - 1f, minZ - 1f), new Vector3(maxX - minX + 2f, maxY - minY + 2f, maxZ - minZ + 2f));
    }

    /// <summary>Gives each instance its color, and each heap the number that picks its cinders.</summary>
    /// <remarks>
    /// <para>Purpose: Each instance's color is the kind's palette color with the spot's shade.</para>
    /// <para>When to use: When a group is made.</para>
    /// <para>Expected outcome: Every instance is colored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="multi">The group's multimesh, made with room for every spot.</param>
    /// <param name="kind">The group's kind.</param>
    /// <param name="spots">The group's spots, in instance order.</param>
    public static void Paint(MultiMesh multi, HintKind kind, ImmutableArray<HintSpot> spots)
    {
        Color baseColor = LinearOf(HintKinds.ColorOf(kind));
        for (int index = 0; index < spots.Length; index++)
        {
            float shade = 1f + (float)spots[index].Shade;
            multi.SetInstanceColor(index, new Color(baseColor.R * shade, baseColor.G * shade, baseColor.B * shade));
            if (kind == HintKind.Rubble)
            {
                multi.SetInstanceCustomData(index, new Color((float)RubbleCinders.Seed(spots[index]), 0f, 0f, 0f));
            }
        }
    }

    /// <summary>Gives a color as the engine's linear color.</summary>
    /// <remarks>
    /// <para>Purpose: An instance color is read as linear light, and the table holds sRGB.</para>
    /// <para>When to use: By <see cref="Paint"/>.</para>
    /// <para>Expected outcome: The same color in linear light.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The sRGB color.</param>
    private static Color LinearOf(AgentWars.Presentation.Map.RgbColor color) => new Color(color.R / 255f, color.G / 255f, color.B / 255f).SrgbToLinear();
}
