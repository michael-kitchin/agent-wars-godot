using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Cuts the unit coins and their stems out of the build markers, so the coins look drawn over them.</summary>
/// <remarks>
/// <para>Purpose: A build marker is a button over the 3D map, and so it would cover any coin in front of it. The owner asked for the units and their stems to lie over the markers, so each marker's shader drops the pixels inside a coin's circle or along its stem, from shapes taken from the map's coins each frame.</para>
/// <para>When to use: The marker layer sets <see cref="Material"/> on each button and calls <see cref="Update"/> after it placed them.</para>
/// <para>Expected outcome: A marker shows only where no coin or stem stands in front of it. At most <see cref="MaxShapes"/> coins are cut out, the nearest the window's middle first in the order the tree holds them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CoinMask
{
    /// <summary>The group that every coin stack's root joins.</summary>
    public const string CoinGroup = "UnitCoins";

    /// <summary>How many coins and stems the shader can cut out.</summary>
    private const int MaxShapes = 64;

    /// <summary>How much larger than a coin's face the cut is, for the pile, the rim and the edge.</summary>
    private const float CoinPad = 1.25f;

    /// <summary>The shader: circles and thick segments in the layer's own coordinates.</summary>
    private const string ShaderCode = """
        shader_type canvas_item;

        uniform vec4 circles[64];
        uniform vec4 stems[64];
        uniform vec4 stem_widths[16];
        uniform int circle_count = 0;
        uniform int stem_count = 0;

        varying vec2 at;

        void vertex() {
            at = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
        }

        void fragment() {
            for (int index = 0; index < circle_count; index++) {
                if (distance(at, circles[index].xy) < circles[index].z) {
                    discard;
                }
            }

            for (int index = 0; index < stem_count; index++) {
                vec2 a = stems[index].xy;
                vec2 b = stems[index].zw;
                vec2 ab = b - a;
                float t = clamp(dot(at - a, ab) / max(dot(ab, ab), 0.0001), 0.0, 1.0);
                if (distance(at, a + (ab * t)) < stem_widths[index / 4][index % 4]) {
                    discard;
                }
            }
        }
        """;

    private readonly Vector4[] _circles = new Vector4[MaxShapes];
    private readonly Vector4[] _stems = new Vector4[MaxShapes];
    private readonly Vector4[] _widths = new Vector4[MaxShapes / 4];

    /// <summary>The material that every marker button draws with.</summary>
    /// <remarks>
    /// <para>Purpose: One material, so one update cuts every marker.</para>
    /// <para>When to use: Set it on each marker button.</para>
    /// <para>Expected outcome: The material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ShaderMaterial Material { get; } = new() { Shader = new Shader { Code = ShaderCode } };

    /// <summary>Takes the coins' shapes on the screen from the map.</summary>
    /// <remarks>
    /// <para>Purpose: A coin faces the camera, so its face is a circle on the screen, whose radius is the distance to a point one radius up along the camera's up direction. Its stem runs from the coin's root to the stem's foot.</para>
    /// <para>When to use: After the markers were placed, each frame that any shows.</para>
    /// <para>Expected outcome: The shader's shapes match the visible coins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The marker layer, whose tree holds the coins.</param>
    public void Update(Control layer)
    {
        int circles = 0;
        int stems = 0;
        foreach (Node node in layer.GetTree().GetNodesInGroup(CoinGroup))
        {
            if (circles >= MaxShapes || node is not Node3D root || !root.IsVisibleInTree() || root.GetViewport().GetCamera3D() is not { } camera)
            {
                continue;
            }

            Vector3 center = root.GlobalPosition;
            if (camera.IsPositionBehind(center))
            {
                continue;
            }

            float radius = UnitCoinRadius * root.GlobalBasis.Scale.X;
            Vector2 middle = camera.UnprojectPosition(center);
            float radiusPx = middle.DistanceTo(camera.UnprojectPosition(center + (camera.GlobalBasis.Y * radius))) * CoinPad;
            _circles[circles++] = new Vector4(middle.X, middle.Y, radiusPx, 0f);
            if (root.GetNodeOrNull<Node3D>("Foot") is { } foot && foot.Visible && !camera.IsPositionBehind(foot.GlobalPosition))
            {
                Vector2 end = camera.UnprojectPosition(foot.GlobalPosition);
                _stems[stems] = new Vector4(middle.X, middle.Y, end.X, end.Y);
                _widths[stems / 4][stems % 4] = Mathf.Max(2.5f, radiusPx * 0.14f);
                stems++;
            }
        }

        Material.SetShaderParameter("circles", _circles);
        Material.SetShaderParameter("stems", _stems);
        Material.SetShaderParameter("stem_widths", _widths);
        Material.SetShaderParameter("circle_count", circles);
        Material.SetShaderParameter("stem_count", stems);
    }

    /// <summary>The radius of a coin's face in its own units, before the root's scale.</summary>
    private static float UnitCoinRadius => (float)AgentWars.Presentation.Surface.TokenPlacement.Radius;
}
