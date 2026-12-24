using AgentWars.Godot.Terrain;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Cuts the unit coins and their stems out of the build markers, so the coins look drawn over them and take the clicks there.</summary>
/// <remarks>
/// <para>Purpose: A build marker is a button over the 3D map, and so it would cover any coin in front of it. The owner asked for the units and their stems to lie over the markers, so each marker's shader drops the pixels inside a coin's pile, its count badge or along its stem, and <see cref="Covers"/> lets a click there reach the coin.</para>
/// <para>When to use: The marker layer sets <see cref="Material"/> on each button, calls <see cref="Update"/> after it placed them, and asks <see cref="Covers"/> before a button takes a point.</para>
/// <para>Expected outcome: A marker shows and takes clicks only where no coin or stem stands in front of it. Only the coins near a visible marker are cut, at most <see cref="MaxShapes"/> circles and as many stems, in the order the tree holds the coins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CoinMask
{
    /// <summary>How many circles, and how many stems, the shader can cut out.</summary>
    private const int MaxShapes = 64;

    /// <summary>How much larger than a coin's face the cut is, for the rim and the edge.</summary>
    private const float CoinPad = 1.25f;

    /// <summary>The count badge's cut, as a share of the coin's cut: the badge is about 0.9 of a coin's radius across.</summary>
    private const float BadgeShare = 0.5f;

    /// <summary>The narrowest stem cut, in pixels, so a far stem still covers its line.</summary>
    private const float StemMinPx = 2.5f;

    /// <summary>A stem's cut as a share of its coin's cut.</summary>
    private const float StemShare = 0.14f;

    /// <summary>The shader: circles and thick segments in the layer's own coordinates, with arrays of <see cref="MaxShapes"/>.</summary>
    private static readonly string ShaderCode = $$"""
        shader_type canvas_item;

        uniform vec4 circles[{{MaxShapes}}];
        uniform vec4 stems[{{MaxShapes}}];
        uniform vec4 stem_widths[{{MaxShapes / 4}}];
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

    /// <summary>The circles of this frame: the center in x and y and the radius in z, in the layer's coordinates.</summary>
    private readonly Vector4[] _circles = new Vector4[MaxShapes];

    /// <summary>The stems of this frame: the coin end in x and y and the foot in z and w.</summary>
    private readonly Vector4[] _stems = new Vector4[MaxShapes];

    /// <summary>The half widths of the stems, four to an element, as the shader reads them.</summary>
    private readonly Vector4[] _widths = new Vector4[MaxShapes / 4];

    /// <summary>The shapes last sent to the shader, so that a frame with the same shapes sends nothing.</summary>
    private readonly Vector4[] _sentCircles = new Vector4[MaxShapes];

    /// <summary>The stems last sent to the shader.</summary>
    private readonly Vector4[] _sentStems = new Vector4[MaxShapes];

    /// <summary>The stem widths last sent to the shader.</summary>
    private readonly Vector4[] _sentWidths = new Vector4[MaxShapes / 4];

    /// <summary>How many of <see cref="_circles"/> are in use.</summary>
    private int _circleCount;

    /// <summary>How many of <see cref="_stems"/> are in use.</summary>
    private int _stemCount;

    /// <summary>The counts last sent, or -1 before the first send.</summary>
    private (int Circles, int Stems) _sentCounts = (-1, -1);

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
    /// <para>Purpose: A coin faces the camera, so its face is a circle on the screen, whose radius is the distance to a point one radius up along the camera's up direction. A pile's cut spans its bottom and top coins, its badge has a cut of its own, and its stem runs from the coin's root to the stem's foot. A coin far from every marker takes no slot.</para>
    /// <para>When to use: After the markers were placed, each frame that any shows.</para>
    /// <para>Expected outcome: The shader's shapes match the coins near the markers, and are sent only when they changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The marker layer, whose tree holds the coins.</param>
    /// <param name="near">The box around every visible marker, in the layer's coordinates. An empty box cuts nothing.</param>
    public void Update(Control layer, Rect2 near)
    {
        _circleCount = 0;
        _stemCount = 0;
        if (near.Size != Vector2.Zero && layer.GetViewport().GetCamera3D() is { } camera)
        {
            foreach (Node node in layer.GetTree().GetNodesInGroup(CoinNodes.Group))
            {
                if (_circleCount >= MaxShapes)
                {
                    break;
                }

                if (node is Node3D root && root.IsVisibleInTree())
                {
                    Take(root, camera, near);
                }
            }
        }

        Send();
    }

    /// <summary>Tells whether a point lies inside a cut.</summary>
    /// <remarks>
    /// <para>Purpose: A marker gives the point to the coin there, as it gives it the pixels.</para>
    /// <para>When to use: By a marker button's hit test, and by the layer's own test of a point.</para>
    /// <para>Expected outcome: True inside a circle or along a stem of the last update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point, in the layer's coordinates.</param>
    public bool Covers(Vector2 point)
    {
        for (int index = 0; index < _circleCount; index++)
        {
            if (point.DistanceTo(new Vector2(_circles[index].X, _circles[index].Y)) < _circles[index].Z)
            {
                return true;
            }
        }

        for (int index = 0; index < _stemCount; index++)
        {
            var a = new Vector2(_stems[index].X, _stems[index].Y);
            var b = new Vector2(_stems[index].Z, _stems[index].W);
            Vector2 ab = b - a;
            float t = Mathf.Clamp((point - a).Dot(ab) / Mathf.Max(ab.Dot(ab), 0.0001f), 0f, 1f);
            if (point.DistanceTo(a + (ab * t)) < _widths[index / 4][index % 4])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds one stack's shapes, when they come near a marker.</summary>
    /// <param name="root">The stack's root.</param>
    /// <param name="camera">The map's camera.</param>
    /// <param name="near">The box around every visible marker.</param>
    private void Take(Node3D root, Camera3D camera, Rect2 near)
    {
        Vector3 bottom = root.GlobalPosition;
        if (camera.IsPositionBehind(bottom))
        {
            return;
        }

        float radius = UnitCoinRadius * root.GlobalBasis.Scale.X;
        Vector2 low = camera.UnprojectPosition(bottom);
        float radiusPx = low.DistanceTo(camera.UnprojectPosition(bottom + (camera.GlobalBasis.Y * radius))) * CoinPad;
        Vector2 high = root.GetNodeOrNull<Node3D>(CoinNodes.Symbol) is { } symbol ? camera.UnprojectPosition(symbol.GlobalPosition) : low;
        Vector2 middle = (low + high) / 2f;
        float span = radiusPx + (low.DistanceTo(high) / 2f);
        bool coinNear = near.Grow(span).HasPoint(middle);
        if (coinNear)
        {
            _circles[_circleCount++] = new Vector4(middle.X, middle.Y, span, 0f);
            if (_circleCount < MaxShapes && root.GetNodeOrNull<Node3D>(CoinNodes.Badge) is { Visible: true } badge)
            {
                Vector2 at = camera.UnprojectPosition(badge.GlobalPosition);
                _circles[_circleCount++] = new Vector4(at.X, at.Y, radiusPx * BadgeShare, 0f);
            }
        }

        if (_stemCount < MaxShapes && root.GetNodeOrNull<Node3D>(CoinNodes.Foot) is { Visible: true } foot && !camera.IsPositionBehind(foot.GlobalPosition))
        {
            Vector2 end = camera.UnprojectPosition(foot.GlobalPosition);
            float width = Mathf.Max(StemMinPx, radiusPx * StemShare);
            if (coinNear || near.Grow(width).Intersects(new Rect2(low, Vector2.Zero).Expand(end)))
            {
                _stems[_stemCount] = new Vector4(low.X, low.Y, end.X, end.Y);
                _widths[_stemCount / 4][_stemCount % 4] = width;
                _stemCount++;
            }
        }
    }

    /// <summary>Sends the shapes to the shader when they differ from those last sent.</summary>
    private void Send()
    {
        bool same = _sentCounts == (_circleCount, _stemCount)
            && _circles.AsSpan(0, _circleCount).SequenceEqual(_sentCircles.AsSpan(0, _circleCount))
            && _stems.AsSpan(0, _stemCount).SequenceEqual(_sentStems.AsSpan(0, _stemCount))
            && _widths.AsSpan().SequenceEqual(_sentWidths);
        if (same)
        {
            return;
        }

        _circles.CopyTo(_sentCircles, 0);
        _stems.CopyTo(_sentStems, 0);
        _widths.CopyTo(_sentWidths, 0);
        _sentCounts = (_circleCount, _stemCount);
        Material.SetShaderParameter("circles", _circles);
        Material.SetShaderParameter("stems", _stems);
        Material.SetShaderParameter("stem_widths", _widths);
        Material.SetShaderParameter("circle_count", _circleCount);
        Material.SetShaderParameter("stem_count", _stemCount);
    }

    /// <summary>The radius of a coin's face in its own units, before the root's scale.</summary>
    private static float UnitCoinRadius => (float)AgentWars.Presentation.Surface.TokenPlacement.Radius;
}
