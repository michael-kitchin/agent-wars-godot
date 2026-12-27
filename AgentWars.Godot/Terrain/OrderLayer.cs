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
internal sealed class OrderLayer : IGroundLayer, ILookSwitchLayer
{
    /// <summary>How solid attack lines and previews are, as the reference's 55%.</summary>
    private const float FaintAlpha = 0.55f;

    /// <summary>How solid the reach outline is, as the reference's 75%.</summary>
    private const float ReachAlpha = 0.75f;

    /// <summary>The terrain that the lines stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The nodes that were built for the last input.</summary>
    private readonly List<MeshInstance3D> _nodes = [];

    /// <summary>The materials made so far, by their settings.</summary>
    private readonly Dictionary<(RgbColor Color, float Alpha, (float Dash, float Gap) Pattern, LineMotion Motion), ShaderMaterial> _materials = [];

    /// <summary>The lines last shown.</summary>
    private ImmutableArray<OrderLineSpec> _lines = [];

    /// <summary>The reach outline last shown.</summary>
    private ImmutableArray<ImmutableArray<LatLng>> _reach = [];

    /// <summary>The hex that carries the X, or null.</summary>
    private HexCell? _invalid;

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
    /// <param name="invalid">The hex that gets the X of an order that cannot be given, or null.</param>
    public void Show(SeatId? seat, ImmutableArray<OrderLineSpec> lines, ImmutableArray<ImmutableArray<LatLng>> reach, HexCell? invalid)
    {
        _seat = seat;
        _lines = lines;
        _reach = reach;
        _invalid = invalid;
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

    /// <summary>Draws the lines again with or without their flow.</summary>
    /// <remarks>
    /// <para>Purpose: The Route flow row decides whether the lines move, which is part of how each line is built.</para>
    /// <para>When to use: By the scene, after a row changed.</para>
    /// <para>Expected outcome: The same lines with the motion that the row allows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        if (_terrain.Ground is { } ground)
        {
            Rebuild(ground);
        }
    }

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
            ImmutableArray<RoutePart> parts = RouteLine.Build(ground, line.Hexes);
            if (line.Arcs)
            {
                parts = FlightArc.Raise(parts, ground.Surface.Frame.WorldWidth);
            }

            Add(parts, new LineStroke(line.Style, OrderLineWidths.For(line.Style)), line.Preview || IsAttack(line.Style) ? FaintAlpha : 1f, line.Arrow, MotionOf(line));
        }

        if (_invalid is { } invalid && _seat is not null)
        {
            // The X is a plain stroke in the seat's map color, with no casing and no arrow, as in the reference.
            foreach (ImmutableArray<LatLng> stroke in InvalidCross.Strokes(invalid))
            {
                Add(RouteLine.Build(ground, stroke), new LineStroke(OrderLineStyle.MovementSolid, OrderLineWidths.Movement), 1f, false, default, withCasing: false);
            }
        }

        foreach (ImmutableArray<LatLng> loop in _reach)
        {
            // The reach outline is not an order line, so it keeps the movement width under its attack stroke.
            Add(RouteLine.Build(ground, loop), new LineStroke(OrderLineStyle.AttackDashed, OrderLineWidths.Movement), ReachAlpha, false, new LineMotion(OrderLineLook.FlowSpeed));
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
    /// <param name="stroke">The stroke and its widths.</param>
    /// <param name="alpha">How solid the line is.</param>
    /// <param name="arrow">Whether the line ends in an arrowhead.</param>
    /// <param name="motion">How the dashes or the band move. The casing takes its speed without the band.</param>
    /// <param name="withCasing">Whether the white casing is drawn under the core.</param>
    private void Add(ImmutableArray<RoutePart> parts, LineStroke stroke, float alpha, bool arrow, LineMotion motion, bool withCasing = true)
    {
        // Only a seat that plays has march lines, and a view without a seat has no lines at all.
        RgbColor core = IsAttack(stroke.Style) || _seat is not { } seat ? ChromeColors.Attack : SeatPalettes.Of(seat).Map;
        (float Dash, float Gap) pattern = stroke.Style switch
        {
            OrderLineStyle.MovementDashed or OrderLineStyle.AttackDashed => OrderLineLook.Dashed,
            OrderLineStyle.AttackDotted => OrderLineLook.Dotted,
            _ => OrderLineLook.Solid,
        };
        ShaderMaterial casing = MaterialOf(OrderLineLook.Casing, alpha * OrderLineLook.CasingAlpha, pattern, motion.WithoutBand());
        ShaderMaterial body = MaterialOf(core, alpha, pattern, motion);
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            if (withCasing)
            {
                _nodes.Add(OrderLineLook.Attach(_terrain, part, RibbonMeshes.Ribbon(part.Points, stroke.Widths.CasingHalf), casing, 0.0));
            }

            _nodes.Add(OrderLineLook.Attach(_terrain, part, RibbonMeshes.Ribbon(part.Points, stroke.Widths.CoreHalf), body, OrderLineLook.CoreLift));
            if (arrow && index == parts.Length - 1)
            {
                _nodes.Add(OrderLineLook.Attach(_terrain, part, OrderLineLook.Arrow(part, stroke.Widths), MaterialOf(core, alpha, OrderLineLook.Solid, default), OrderLineLook.ArrowLift));
            }
        }
    }

    /// <summary>A line's stroke and widths.</summary>
    /// <remarks>
    /// <para>Purpose: The reach outline is dashed like an attack and as wide as a march, so the two are set apart.</para>
    /// <para>When to use: With <see cref="Add"/>.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Style">The stroke.</param>
    /// <param name="Widths">The widths.</param>
    private readonly record struct LineStroke(OrderLineStyle Style, OrderLineWidths Widths);

    /// <summary>Gives how a line's pattern moves.</summary>
    /// <remarks>
    /// <para>Purpose: A flowing line's dashes run toward its target, and a solid one carries a pale band. Nothing moves with the effect off, or on a line that does not flow.</para>
    /// <para>When to use: By <see cref="Rebuild"/>.</para>
    /// <para>Expected outcome: A still motion, the dashes' or the band's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    private static LineMotion MotionOf(OrderLineSpec line)
    {
        if (!line.Flows || !LookSwitches.IsOn(LookEffect.RouteFlow) || Chrome.MotionSetting.Reduced)
        {
            return default;
        }

        return line.Style is OrderLineStyle.MovementSolid or OrderLineStyle.AttackSolid ? LineMotion.Band : LineMotion.Dashes;
    }

    /// <summary>Tells whether a stroke is an attack's.</summary>
    /// <remarks>
    /// <para>Purpose: Attacks are crimson and see-through, and movement has the seat's color.</para>
    /// <para>When to use: When a line is drawn.</para>
    /// <para>Expected outcome: True for the three attack strokes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The stroke.</param>
    private static bool IsAttack(OrderLineStyle style) => style is OrderLineStyle.AttackSolid or OrderLineStyle.AttackDashed or OrderLineStyle.AttackDotted;

    /// <summary>Gives the material of a look, made once.</summary>
    /// <remarks>
    /// <para>Purpose: The lines are rebuilt on every selection change, and their looks are few.</para>
    /// <para>When to use: By <see cref="Add"/>.</para>
    /// <para>Expected outcome: The same material for the same look.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">How solid the line is.</param>
    /// <param name="pattern">The dash and gap.</param>
    /// <param name="motion">How the dashes or the band move.</param>
    private ShaderMaterial MaterialOf(RgbColor color, float alpha, (float Dash, float Gap) pattern, LineMotion motion)
    {
        if (!_materials.TryGetValue((color, alpha, pattern, motion), out ShaderMaterial? material))
        {
            material = OrderLineLook.MaterialOf(color, alpha, pattern, motion);
            _materials[(color, alpha, pattern, motion)] = material;
        }

        return material;
    }
}
