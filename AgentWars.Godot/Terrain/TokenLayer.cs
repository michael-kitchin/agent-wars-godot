using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the sample coins above the ground.</summary>
/// <remarks>
/// <para>Purpose: Plain cylinders with a lighter rim in the side's color and no token art. A stack is three slightly offset coins with a <c>Label3D</c> count. Coins cast shadows. Each coin is a child of the terrain column it stands on, so it moves with the ground when the world scrolls, and its height follows <see cref="TokenPlacement"/> and so changes with the relief.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once and <see cref="Refresh"/> after the relief changes.</para>
/// <para>Expected outcome: Each coin hovers above the highest ground within its radius.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TokenLayer
{
    /// <summary>The vertical step between coins in a stack.</summary>
    /// <remarks>
    /// <para>Purpose: A coin is 0.35 thick, so a step of 0.4 leaves a gap.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 0.4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const float StackStep = 0.4f;

    /// <summary>The coin nodes and their home world positions.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Refresh"/> set each coin's height again.</para>
    /// <para>When to use: By <see cref="Refresh"/>.</para>
    /// <para>Expected outcome: One entry for each sample coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<(Node3D Node, double X, double Z)> _coins = [];

    /// <summary>Makes the coins and adds each to its column.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the meshes and places them.</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: Coin nodes under the terrain columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain view.</param>
    /// <param name="coins">The sample coins.</param>
    /// <param name="colors">The side colors.</param>
    public void Build(TerrainView terrain, ImmutableArray<SampleCoin> coins, ImmutableArray<RgbColor> colors)
    {
        SurfaceFrame frame = terrain.Ground!.Surface.Frame;
        foreach (SampleCoin coin in coins)
        {
            WorldPoint at = frame.WorldAt(AgentWars.Core.Geometry.HexGrid.Center(coin.Cell));
            Color color = ToColor(colors[Math.Min(coin.Side, colors.Length - 1)]);
            var node = new Node3D { Name = $"Coin{coin.Cell}" };
            for (int index = 0; index < coin.Count; index++)
            {
                node.AddChild(MakeCoin(color, new Vector3(index * 0.25f, index * StackStep, index * 0.12f)));
            }

            if (coin.Count > 1)
            {
                node.AddChild(new Label3D
                {
                    Text = coin.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    FontSize = 96,
                    PixelSize = 0.012f,
                    Position = new Vector3(0f, ((coin.Count - 1) * StackStep) + 1.4f, 0f),
                    NoDepthTest = true,
                });
            }

            terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X)).AddChild(node);
            _coins.Add((node, at.X, at.Z));
        }

        Refresh(terrain.Ground!);
    }

    /// <summary>Sets each coin's height from the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The underside hovers 1.7 units above the highest ground within the radius, which changes with the relief.</para>
    /// <para>When to use: After the build and after the relief changes.</para>
    /// <para>Expected outcome: Each coin's node is at its X, height and Z in its column's home coordinates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach ((Node3D node, double x, double z) in _coins)
        {
            node.Position = new Vector3((float)x, (float)TokenPlacement.UndersideHeight(ground, x, z, TokenPlacement.SampleHover), (float)z);
        }
    }

    /// <summary>Turns a neutral color into an engine color.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation project has no engine types.</para>
    /// <para>When to use: By the layers.</para>
    /// <para>Expected outcome: The same color with full alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    public static Color ToColor(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>Makes one coin: a cylinder and a lighter rim.</summary>
    /// <remarks>
    /// <para>Purpose: The coin's shape, with its underside at the node's origin.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A node with two meshes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The side color.</param>
    /// <param name="offset">The offset in the stack.</param>
    private static Node3D MakeCoin(Color color, Vector3 offset)
    {
        float thickness = (float)TokenPlacement.Thickness;
        float radius = (float)TokenPlacement.Radius;
        var coin = new Node3D { Position = offset };
        coin.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = thickness, RadialSegments = 32, Rings = 1 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color.Darkened(0.15f), Roughness = 0.7f },
            Position = new Vector3(0f, thickness / 2f, 0f),
        });
        coin.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = radius * 0.86f, OuterRadius = radius, Rings = 32, RingSegments = 6 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = color.Lightened(0.45f), Roughness = 0.5f },
            Scale = new Vector3(1f, 0.45f, 1f),
            Position = new Vector3(0f, thickness, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        return coin;
    }
}
