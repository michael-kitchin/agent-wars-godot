using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>How every order line is drawn, queued or played back.</summary>
/// <remarks>
/// <para>Purpose: The reference draws queued orders, previews and playback attacks with one stroke, so the widths, the casing, the dash patterns and the arrowhead have one home here.</para>
/// <para>When to use: By <see cref="OrderLayer"/> and <see cref="PlaybackLayer"/>.</para>
/// <para>Expected outcome: Ribbons that look alike in both layers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderLineLook
{
    /// <summary>Half the width of the colored line, in world units: 0.045 of a hex, so that the lines hide little of a busy map.</summary>
    public const double CoreHalfWidth = 0.225;

    /// <summary>Half the width of the casing under it, which shows 0.175 on each side of the line.</summary>
    public const double CasingHalfWidth = 0.4;

    /// <summary>How far above the casing the colored line lies.</summary>
    public const double CoreLift = 0.05;

    /// <summary>How far above the casing the arrowhead lies.</summary>
    public const double ArrowLift = 0.1;

    /// <summary>How solid the white casing is under a solid line.</summary>
    public const float CasingAlpha = 0.8f;

    /// <summary>How fast moving dashes run, in world units a second.</summary>
    public const float FlowSpeed = 3f;

    /// <summary>The length of an arrowhead. Three quarters of what a line twice as wide had, so that a head still reads as a head.</summary>
    private const double ArrowLength = 1.65;

    /// <summary>Half the width of an arrowhead, in the same share as its length.</summary>
    private const double ArrowHalfWidth = 0.9;

    /// <summary>The white of the casing.</summary>
    public static readonly RgbColor Casing = new(255, 255, 255);

    /// <summary>The dash and gap of a solid line.</summary>
    public static readonly (float Dash, float Gap) Solid = (0f, 0f);

    /// <summary>The dash and gap of a dashed line.</summary>
    public static readonly (float Dash, float Gap) Dashed = (2.4f, 1.8f);

    /// <summary>The dash and gap of a dotted line.</summary>
    public static readonly (float Dash, float Gap) Dotted = (0.7f, 1.3f);

    /// <summary>The shader of every line.</summary>
    private static readonly Shader LineShader = GD.Load<Shader>("res://Terrain/order_line.gdshader");

    /// <summary>Makes a line's material.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the shader's color and dash pattern.</para>
    /// <para>When to use: Once for each look. A playback line has materials of its own, because it grows.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">How solid the line is.</param>
    /// <param name="pattern">The dash and gap in world units.</param>
    /// <param name="speed">How fast the dashes run, 0 for dashes that stand still.</param>
    public static ShaderMaterial MaterialOf(RgbColor color, float alpha, (float Dash, float Gap) pattern, float speed) =>
        MaterialOf(color, alpha, pattern, new LineMotion(speed));

    /// <summary>Makes a line's material with a motion that may include a band.</summary>
    /// <remarks>
    /// <para>Purpose: A solid line that flows needs the shader's band as well as a speed.</para>
    /// <para>When to use: Once for each look, for the order lines.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">How solid the line is.</param>
    /// <param name="pattern">The dash and gap in world units.</param>
    /// <param name="motion">How the pattern moves.</param>
    public static ShaderMaterial MaterialOf(RgbColor color, float alpha, (float Dash, float Gap) pattern, LineMotion motion)
    {
        var material = new ShaderMaterial { Shader = LineShader, RenderPriority = MapDrawOrder.OrderLines };
        material.SetShaderParameter("line_color", TokenLayer.ToColor(color) with { A = alpha });
        material.SetShaderParameter("dash", pattern.Dash);
        material.SetShaderParameter("gap", pattern.Gap);
        material.SetShaderParameter("speed", motion.Speed);
        material.SetShaderParameter("band_period", motion.BandPeriod);
        return material;
    }

    /// <summary>Makes the arrowhead at the end of a part.</summary>
    /// <remarks>
    /// <para>Purpose: Every arrowhead has the same size.</para>
    /// <para>When to use: For the last part of a line.</para>
    /// <para>Expected outcome: A mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    public static ArrayMesh Arrow(RoutePart part) => RibbonMeshes.Arrow(part.Points, ArrowLength, ArrowHalfWidth);

    /// <summary>Puts a mesh of a line on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The node goes under the part's terrain column, so it scrolls with the ground, and gets the box of its points, because the shader moves nothing.</para>
    /// <para>When to use: For each ribbon and arrowhead.</para>
    /// <para>Expected outcome: A node in the scene, which the caller frees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="part">The part of the line.</param>
    /// <param name="mesh">The mesh.</param>
    /// <param name="material">The material.</param>
    /// <param name="lift">The height above the line's points.</param>
    public static MeshInstance3D Attach(TerrainView terrain, RoutePart part, ArrayMesh mesh, ShaderMaterial material, double lift)
    {
        var node = new MeshInstance3D
        {
            Mesh = mesh,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = RibbonMeshes.Box(part.Points),
            Position = new Vector3(0f, (float)lift, 0f),
        };
        terrain.ColumnAt(part.Column).AddChild(node);
        return node;
    }
}
