using AgentWars.Core.Units;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The shared meshes, materials and symbol pictures of unit coins.</summary>
/// <remarks>
/// <para>Purpose: Makes one mesh for each shape and one material for each color, so a view with hundreds of coins creates no new resource.</para>
/// <para>When to use: One kit for a <see cref="UnitLayer"/>.</para>
/// <para>Expected outcome: The same material object for the same color.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitCoinKit
{
    /// <summary>The coin body.</summary>
    public CylinderMesh Body { get; } = new() { TopRadius = Radius, BottomRadius = Radius, Height = Thickness, RadialSegments = 32, Rings = 1 };

    /// <summary>The raised rim.</summary>
    public TorusMesh Rim { get; } = new() { InnerRadius = Radius * 0.86f, OuterRadius = Radius, Rings = 32, RingSegments = 6 };

    /// <summary>The ring that lies on the ground under a selected stack.</summary>
    /// <remarks>
    /// <para>Purpose: One shared mesh for every gold selection ring, wider than the coin so it shows around it.</para>
    /// <para>When to use: By the unit layer.</para>
    /// <para>Expected outcome: A thin torus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TorusMesh SelectionRing { get; } = new() { InnerRadius = Radius * 1.3f, OuterRadius = Radius * 1.6f, Rings = 48, RingSegments = 8 };

    /// <summary>The gold of the selection ring.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ring unlit and over the ground, so it stays readable on seat 6's gold and under hills.</para>
    /// <para>When to use: By the unit layer.</para>
    /// <para>Expected outcome: An unshaded material in the selection color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandardMaterial3D SelectionMaterial { get; } = new()
    {
        AlbedoColor = TokenLayer.ToColor(ChromeColors.Selection),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        NoDepthTest = true,
        RenderPriority = MapDrawOrder.CoinSelection,
    };

    /// <summary>The flat quad that carries a symbol.</summary>
    public QuadMesh Symbol { get; } = new() { Size = new Vector2(Radius * 1.8f, Radius * 1.8f), Orientation = PlaneMesh.OrientationEnum.Y };

    /// <summary>The body materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _bodies = [];

    /// <summary>The rim materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _rims = [];

    /// <summary>The symbol materials by type, glyph color and see-through flag.</summary>
    private readonly Dictionary<(string, Color, float), StandardMaterial3D> _symbols = [];

    /// <summary>The coin radius in world units.</summary>
    private static readonly float Radius = (float)AgentWars.Presentation.Surface.TokenPlacement.Radius;

    /// <summary>The coin thickness in world units.</summary>
    private static readonly float Thickness = (float)AgentWars.Presentation.Surface.TokenPlacement.Thickness;

    /// <summary>Gives the body material of a seat color.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses one material for every coin of a color.</para>
    /// <para>When to use: When a coin gets its color.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The seat's map color.</param>
    /// <param name="alpha">How solid the coin is: 1 for a solid coin, 0.5 or 0.3 for a last-seen marker, and steps between for a coin that fades.</param>
    public StandardMaterial3D BodyOf(RgbColor color, float alpha) =>
        Cached(_bodies, (TokenLayer.ToColor(color), alpha), key => Make(key.Item1, key.Item2));

    /// <summary>Gives the rim material of a seat color.</summary>
    /// <remarks>
    /// <para>Purpose: The rim has its own color: white for a seat, light gray for Neutral.</para>
    /// <para>When to use: When a coin gets its color.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The rim color.</param>
    /// <param name="alpha">How solid the coin is: 1 for a solid coin, 0.5 or 0.3 for a last-seen marker. The rim and the symbol are drawn more solid than the body, so that they read over dark sea and pale ice.</param>
    public StandardMaterial3D RimOf(RgbColor color, float alpha) =>
        Cached(_rims, (TokenLayer.ToColor(color), alpha), key => Make(key.Item1, key.Item2 < 1f ? Math.Min(1f, key.Item2 + 0.4f) : 1f));

    /// <summary>Gives the material of a type's symbol.</summary>
    /// <remarks>
    /// <para>Purpose: The picture comes from <c>Assets/Units</c>. A mixed pile uses the gray coin and a dark glyph.</para>
    /// <para>When to use: When a coin shows its top unit.</para>
    /// <para>Expected outcome: An unshaded material with the picture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The picture's name: a unit type in lower case, or <c>mixed</c>.</param>
    /// <param name="glyph">The glyph color: white, the Neutral light gray, or dark for a mixed pile.</param>
    /// <param name="alpha">How solid the coin is: 1 for a solid coin, 0.5 for a last-seen marker, and steps between for a coin that fades.</param>
    public StandardMaterial3D SymbolOf(string name, RgbColor glyph, float alpha) =>
        Cached(_symbols, (name, TokenLayer.ToColor(glyph), alpha), key =>
        {
            var material = new StandardMaterial3D
            {
                AlbedoTexture = GD.Load<Texture2D>($"res://Assets/Units/{key.Item1}.svg"),
                AlbedoColor = new Color(key.Item2, key.Item3 < 1f ? Math.Min(1f, key.Item3 * 2f) : 1f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
                RenderPriority = MapDrawOrder.CoinSymbols,
            };
            return material;
        });

    /// <summary>Gives the symbol's picture name of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: The six pictures are named after the types and the mixed pile.</para>
    /// <para>When to use: When a coin shows its top unit.</para>
    /// <para>Expected outcome: A lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static string NameOf(UnitType type) => type switch
    {
        UnitType.Armor => "armor",
        UnitType.Naval => "naval",
        UnitType.Air => "air",
        UnitType.Missile => "missile",
        _ => "infantry",
    };

    /// <summary>Finds or makes an entry of a cache.</summary>
    /// <remarks>
    /// <para>Purpose: One line for the three caches.</para>
    /// <para>When to use: By the material methods.</para>
    /// <para>Expected outcome: The cached or new material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TKey">The key type.</typeparam>
    /// <param name="cache">The cache.</param>
    /// <param name="key">The key.</param>
    /// <param name="make">Makes a new material.</param>
    private static StandardMaterial3D Cached<TKey>(Dictionary<TKey, StandardMaterial3D> cache, TKey key, Func<TKey, StandardMaterial3D> make) where TKey : notnull
    {
        if (!cache.TryGetValue(key, out StandardMaterial3D? material))
        {
            material = make(key);
            cache[key] = material;
        }

        return material;
    }

    /// <summary>Makes a coin material.</summary>
    /// <remarks>
    /// <para>Purpose: A solid or see-through material in one color. It is unshaded, so the sun and the sky do not wash a seat's color out and the coin shows the map color of its seat on the screen.</para>
    /// <para>When to use: By the body and rim methods.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">How solid it is.</param>
    private static StandardMaterial3D Make(Color color, float alpha) => new()
    {
        AlbedoColor = alpha < 1f ? new Color(color, alpha) : color,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        RenderPriority = MapDrawOrder.CoinBodies,
    };
}
