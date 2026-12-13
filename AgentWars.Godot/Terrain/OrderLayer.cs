using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the lines of a match's orders and the reach of an aim on the ground.</summary>
/// <remarks>
/// <para>Purpose: Turns <see cref="OrderLineSpec"/> values and reach loops into ribbons built with <see cref="RouteLine"/> and <see cref="RibbonMeshes"/>. Each line has a pale casing under a colored core, and the dashes come from a shader that reads the length along the line, so the moving reach outline never needs a new mesh. Lines take no clicks.</para>
/// <para>When to use: The match map adds one, and calls <see cref="Show"/> when the orders, the hover preview or the reach change.</para>
/// <para>Expected outcome: Meshes are made when the input changes and never per frame. A relief change builds the same lines again on the new ground.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class OrderLayer : IGroundLayer
{
    /// <summary>Half the width of a line's core, in world units.</summary>
    private const double CoreHalfWidth = 0.45;

    /// <summary>Half the width of a line's casing, in world units.</summary>
    private const double CasingHalfWidth = 0.8;

    /// <summary>The terrain that the lines stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The shader of every line.</summary>
    private readonly Shader _shader = GD.Load<Shader>("res://Terrain/order_line.gdshader");

    /// <summary>The nodes that were built for the last input.</summary>
    private readonly List<MeshInstance3D> _nodes = [];

    /// <summary>The materials made so far, by their settings.</summary>
    private readonly Dictionary<(RgbColor Color, float Alpha, float Dash, float Gap, float Speed), ShaderMaterial> _materials = [];

    /// <summary>The lines last shown.</summary>
    private ImmutableArray<OrderLineSpec> _lines = [];

    /// <summary>The reach outline last shown.</summary>
    private ImmutableArray<ImmutableArray<LatLng>> _reach = [];

    /// <summary>The seat whose color the movement lines take.</summary>
    private SeatId? _seat;

    /// <summary>Builds the layer.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the terrain the lines are added to.</para>
    /// <para>When to use: Once, when the match map is built.</para>
    /// <para>Expected outcome: A layer that draws nothing yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    public OrderLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Shows new lines and a new reach outline.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces what was drawn.</para>
    /// <para>When to use: When the orders, the preview or the aim's reach change.</para>
    /// <para>Expected outcome: The ground shows the lines and the outline, or nothing when both are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The viewer, for the color of movement lines.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="reach">The loops of the reach outline.</param>
    public void Show(SeatId? seat, ImmutableArray<OrderLineSpec> lines, ImmutableArray<ImmutableArray<LatLng>> reach)
    {
        _seat = seat;
        _lines = lines;
        _reach = reach;
        Rebuild(_terrain.Ground!);
    }

    /// <summary>Builds the lines again on new ground.</summary>
    /// <remarks>
    /// <para>Purpose: A relief change moves every point of every line.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: The same lines on the new heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground) => Rebuild(ground);

    /// <summary>Frees the old nodes and builds the new ones.</summary>
    /// <remarks>
    /// <para>Purpose: Each line makes a casing, a core and, when it ends in an arrow, an arrowhead, for each terrain column it crosses.</para>
    /// <para>When to use: When the input or the ground changes.</para>
    /// <para>Expected outcome: The layer holds exactly the nodes of the current input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    private void Rebuild(DrawnGround ground)
    {
        foreach (MeshInstance3D node in _nodes)
        {
            node.QueueFree();
        }

        _nodes.Clear();
        foreach (OrderLineSpec line in _lines)
        {
            Add(RouteLine.Build(ground, line.Hexes), line.Style, line.Arrow, line.Preview, 0f);
        }

        foreach (ImmutableArray<LatLng> loop in _reach)
        {
            Add(RouteLine.Build(ground, loop), OrderLineStyle.AttackDashed, false, false, 3f);
        }
    }

    /// <summary>Adds the nodes of one line.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the casing and the core ribbons for each part, and an arrowhead at the end of the last part.</para>
    /// <para>When to use: By <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: The nodes are children of their terrain columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts of the line.</param>
    /// <param name="style">The stroke.</param>
    /// <param name="arrow">Whether the line ends in an arrowhead.</param>
    /// <param name="preview">Whether the line is a hover preview.</param>
    /// <param name="speed">How fast the dashes move, in world units for each second.</param>
    private void Add(ImmutableArray<RoutePart> parts, OrderLineStyle style, bool arrow, bool preview, float speed)
    {
        bool attack = style is OrderLineStyle.AttackSolid or OrderLineStyle.AttackDashed or OrderLineStyle.AttackDotted;
        RgbColor core = attack ? ChromeColors.Attack : SeatPalettes.Of(_seat ?? new SeatId(1)).Map;
        float alpha = preview || attack ? 0.55f : 1f;
        (float dash, float gap) = style switch
        {
            OrderLineStyle.MovementDashed or OrderLineStyle.AttackDashed => (2.4f, 1.8f),
            OrderLineStyle.AttackDotted => (0.7f, 1.3f),
            _ => (0f, 0f),
        };
        ShaderMaterial casing = MaterialOf(new RgbColor(235, 238, 242), alpha * 0.8f, dash, gap, speed);
        ShaderMaterial body = MaterialOf(core, alpha, dash, gap, speed);
        ShaderMaterial head = MaterialOf(core, alpha, 0f, 0f, 0f);
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            Attach(part, RibbonMeshes.Ribbon(part.Points, CasingHalfWidth), casing, 0.0);
            Attach(part, RibbonMeshes.Ribbon(part.Points, CoreHalfWidth), body, 0.05);
            if (arrow && index == parts.Length - 1)
            {
                Attach(part, RibbonMeshes.Arrow(part.Points, 2.2, 1.2), head, 0.1);
            }
        }
    }

    /// <summary>Adds one mesh to its terrain column.</summary>
    /// <remarks>
    /// <para>Purpose: Everything that stands on the ground is a child of its column, so it scrolls across 180 degrees. The mesh gets its own bounding box.</para>
    /// <para>When to use: By <see cref="Add"/>.</para>
    /// <para>Expected outcome: A mesh node in the layer's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part that the mesh follows.</param>
    /// <param name="mesh">The mesh.</param>
    /// <param name="material">The material.</param>
    /// <param name="lift">How far above the part's points the mesh is raised, so layers do not fight.</param>
    private void Attach(RoutePart part, ArrayMesh mesh, ShaderMaterial material, double lift)
    {
        var node = new MeshInstance3D
        {
            Mesh = mesh,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = RibbonMeshes.Box(part.Points),
            Position = new Vector3(0f, (float)lift, 0f),
        };
        _terrain.ColumnAt(part.Column).AddChild(node);
        _nodes.Add(node);
    }

    /// <summary>Gives the material for a color and a dash pattern.</summary>
    /// <remarks>
    /// <para>Purpose: Few materials serve every line, so they are made once and kept.</para>
    /// <para>When to use: By <see cref="Add"/>.</para>
    /// <para>Expected outcome: The same material for the same settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">The opacity.</param>
    /// <param name="dash">The dash length, or 0 for a solid line.</param>
    /// <param name="gap">The gap length.</param>
    /// <param name="speed">The speed of the dashes.</param>
    private ShaderMaterial MaterialOf(RgbColor color, float alpha, float dash, float gap, float speed)
    {
        if (_materials.TryGetValue((color, alpha, dash, gap, speed), out ShaderMaterial? known))
        {
            return known;
        }

        var material = new ShaderMaterial { Shader = _shader, RenderPriority = 2 };
        material.SetShaderParameter("line_color", new Color(color.R / 255f, color.G / 255f, color.B / 255f, alpha));
        material.SetShaderParameter("dash", dash);
        material.SetShaderParameter("gap", gap);
        material.SetShaderParameter("speed", speed);
        _materials[(color, alpha, dash, gap, speed)] = material;
        return material;
    }
}
