using AgentWars.Core.Logging;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Symbols;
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

    /// <summary>The visible edge of a coin: a ring swept down and back, with a shade in each vertex.</summary>
    /// <remarks>
    /// <para>Purpose: A coin that faces the camera exactly shows no side, so the edge adds a shaded crescent below it. The shades are vertex colors, so every seat shares this one mesh and only the material's color differs.</para>
    /// <para>When to use: One instance for each coin of a stack, turned with the coin.</para>
    /// <para>Expected outcome: A mesh of 96 vertices, in the coin's own space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ArrayMesh Edge { get; } = BuildEdge();

    /// <summary>The stem under a coin, one unit tall and a little narrower at its foot.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches from the coin's lower rim to the ground. Its radii are the drawn 0.17 and 0.13 units, in the stack's scaled space. The node is stretched to the stem's length.</para>
    /// <para>When to use: One instance for each stack.</para>
    /// <para>Expected outcome: A cylinder of height 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CylinderMesh Stem { get; } = new() { TopRadius = 0.17f / DrawnScale, BottomRadius = 0.13f / DrawnScale, Height = 1f, RadialSegments = 10, Rings = 1 };

    /// <summary>The flat disk that marks the stem's foot on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: Shows where the stem lands, with a radius of 0.4 drawn units.</para>
    /// <para>When to use: One instance for each stack.</para>
    /// <para>Expected outcome: A very flat cylinder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CylinderMesh Foot { get; } = new() { TopRadius = 0.4f / DrawnScale, BottomRadius = 0.4f / DrawnScale, Height = 0.02f, RadialSegments = 16, Rings = 1 };

    /// <summary>The raised rim.</summary>
    public TorusMesh Rim { get; } = new() { InnerRadius = Radius * (float)CoinRim.InnerShare, OuterRadius = Radius, Rings = 32, RingSegments = 6 };

    /// <summary>The rounded rim of a coin: a lathe with a half-round profile and smooth normals.</summary>
    /// <remarks>
    /// <para>Purpose: Lit by the map's sun, so it shows a bright and a darker side. It is built at half the coin's thickness and sits at the body's position, as the edge does, so it turns with the body and lies on the face.</para>
    /// <para>When to use: One instance for each coin of a stack, unless <see cref="LookEffect.Rims"/> is off.</para>
    /// <para>Expected outcome: A mesh in the coin's own space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ArrayMesh BeveledRim { get; } = BuildBeveledRim();

    /// <summary>The ring that lies on the ground under a selected stack.</summary>
    /// <remarks>
    /// <para>Purpose: One shared mesh for every gold selection ring, wider than the coin so it shows around it.</para>
    /// <para>When to use: By the unit layer.</para>
    /// <para>Expected outcome: A thin torus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TorusMesh SelectionRing { get; } = new() { InnerRadius = Radius * 1.3f, OuterRadius = Radius * 1.6f, Rings = 48, RingSegments = 8 };

    /// <summary>The material of a coin's shadow-only copy.</summary>
    /// <remarks>
    /// <para>Purpose: Hashed alpha drops about half of the shadow's texels, which the shadow's blur turns into a lighter shadow.</para>
    /// <para>When to use: For the shadow caster under each coin body.</para>
    /// <para>Expected outcome: A shadow about half as dark as a solid one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandardMaterial3D ShadowMaterial { get; } = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.AlphaHash,
        AlbedoColor = new Color(0f, 0f, 0f, ShadowDensity),
    };

    /// <summary>How dense a coin's shadow is, from 0 to 1.</summary>
    private const float ShadowDensity = 0.45f;

    /// <summary>The gold of the selection ring.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ring unlit and over the ground, so it stays readable on seat 6's gold and under hills. Its priority, below the coin bodies, lets the coins cover it.</para>
    /// <para>When to use: By the unit layer.</para>
    /// <para>Expected outcome: An unshaded material in the selection color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandardMaterial3D SelectionMaterial { get; } = new()
    {
        AlbedoColor = TokenLayer.ToColor(ChromeColors.Selection),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        NoDepthTest = true,
        RenderPriority = MapDrawOrder.SelectionRings,
    };

    /// <summary>The thin outline around the player's coin under the pointer: a dark hairline inside a light band.</summary>
    /// <remarks>
    /// <para>Purpose: Two flat rings in one mesh, with the colors as vertex colors, in the coin's own space and lying in its face plane. The radii come from <see cref="HoverOutline"/>.</para>
    /// <para>When to use: One instance for each coin of a stack, shown for the coin under the pointer.</para>
    /// <para>Expected outcome: A mesh of 192 vertices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ArrayMesh HoverRing { get; } = BuildHoverRing();

    /// <summary>The unshaded material of the hover outline.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the vertex colors with their opacity, so the hairline is 70 percent dark. It has no culling and sits at the coins' priority.</para>
    /// <para>When to use: With <see cref="HoverRing"/>.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StandardMaterial3D HoverMaterial { get; } = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        RenderPriority = MapDrawOrder.CoinBodies,
    };

    /// <summary>The flat quad that carries a symbol.</summary>
    public QuadMesh Symbol { get; } = new() { Size = new Vector2((float)SymbolRelief.Size, (float)SymbolRelief.Size), Orientation = PlaneMesh.OrientationEnum.Y };

    /// <summary>The worker that builds the symbols' mesh data.</summary>
    /// <remarks>
    /// <para>Purpose: The union, polygonizer and triangulator take time, and the first close view must not stop for them. Until the worker has finished, <see cref="ReliefReady"/> is false and the flat pictures show.</para>
    /// <para>When to use: Started when the kit is made.</para>
    /// <para>Expected outcome: Completes on the thread pool. A failure is logged and keeps the flat pictures.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Task _symbolData = StartSymbolDataAsync();

    /// <summary>The engine meshes of the raised symbols by name and direction, made on the main thread.</summary>
    private readonly Dictionary<(string, bool), ArrayMesh> _reliefs = [];

    /// <summary>The raised symbols' materials by glyph color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _reliefMaterials = [];

    /// <summary>The body materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _bodies = [];

    /// <summary>The rim materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _rims = [];

    /// <summary>The lit rim materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _litRims = [];

    /// <summary>The symbol materials by type, glyph color and see-through flag.</summary>
    private readonly Dictionary<(string, Color, float), StandardMaterial3D> _symbols = [];

    /// <summary>The coin radius in world units.</summary>
    private static readonly float Radius = (float)AgentWars.Presentation.Surface.TokenPlacement.Radius;

    /// <summary>How much larger than its own space a stack is drawn.</summary>
    private static readonly float DrawnScale = (float)(TokenStem.DrawnRadius / TokenPlacement.Radius);

    /// <summary>The edge materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _edges = [];

    /// <summary>The stem materials by color and see-through flag.</summary>
    private readonly Dictionary<(Color, float), StandardMaterial3D> _stems = [];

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

    /// <summary>Gives the lit material of a rounded rim.</summary>
    /// <remarks>
    /// <para>Purpose: Unlike the coin's face, the rim takes the sun, so it reads as rounded. It keeps the rim's opacity rule and its draw order, so the names still lie under it.</para>
    /// <para>When to use: When a coin gets its color.</para>
    /// <para>Expected outcome: The same material for the same color and opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The rim color.</param>
    /// <param name="alpha">How solid the coin is.</param>
    public StandardMaterial3D RimLitOf(RgbColor color, float alpha) =>
        Cached(_litRims, (TokenLayer.ToColor(color), alpha), key =>
        {
            StandardMaterial3D material = Make(key.Item1, key.Item2 < 1f ? Math.Min(1f, key.Item2 + 0.4f) : 1f);
            material.ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel;
            material.Roughness = 0.45f;
            material.Metallic = 0f;
            material.DisableReceiveShadows = true;
            return material;
        });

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

    /// <summary>Tells whether the raised symbols' mesh data is built.</summary>
    /// <remarks>
    /// <para>Purpose: The band stays off until the worker is done.</para>
    /// <para>When to use: Each frame, by <see cref="SymbolBand"/>.</para>
    /// <para>Expected outcome: True once all twelve meshes' data is ready, and false when the build failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReliefReady => _symbolData.IsCompletedSuccessfully;

    /// <summary>Gives the engine mesh of a raised symbol.</summary>
    /// <remarks>
    /// <para>Purpose: One mesh for each name and direction, shared by every coin and made on first use.</para>
    /// <para>When to use: When a coin shows a raised symbol, after <see cref="ReliefReady"/> is true.</para>
    /// <para>Expected outcome: The mesh, with its shades as vertex colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The symbol's name.</param>
    /// <param name="mirrored">Whether the symbol faces the other way.</param>
    public ArrayMesh ReliefMeshOf(string name, bool mirrored)
    {
        if (!_reliefs.TryGetValue((name, mirrored), out ArrayMesh? mesh))
        {
            SymbolMeshData data = UnitSymbols.Mesh(name, mirrored);
            // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = data.Positions.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z)).ToArray();
            arrays[(int)Mesh.ArrayType.Color] = data.Shades.Select(shade => new Color((float)shade, (float)shade, (float)shade)).ToArray();
            arrays[(int)Mesh.ArrayType.Index] = data.Indices.ToArray();
            mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            _reliefs[(name, mirrored)] = mesh;
        }

        return mesh;
    }

    /// <summary>Gives the material of a raised symbol.</summary>
    /// <remarks>
    /// <para>Purpose: Unshaded with the glyph's color times the vertex shades, so the top face shows the glyph exactly and the sides are darker. It has no culling, and it goes through the transparent pass by the coin's own rule: a depth pre-pass when solid and plain alpha when see-through.</para>
    /// <para>When to use: When a coin gets its look.</para>
    /// <para>Expected outcome: The same material for the same glyph color and opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="glyph">The glyph color.</param>
    /// <param name="alpha">How solid the coin is. The symbol is drawn twice as solid, as the flat picture is.</param>
    public StandardMaterial3D ReliefOf(RgbColor glyph, float alpha) =>
        Cached(_reliefMaterials, (TokenLayer.ToColor(glyph), alpha), key =>
        {
            StandardMaterial3D material = Make(key.Item1, key.Item2);
            material.AlbedoColor = new Color(key.Item1, key.Item2 < 1f ? Math.Min(1f, key.Item2 * 2f) : 1f);
            material.VertexColorUseAsAlbedo = true;
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            material.RenderPriority = MapDrawOrder.CoinSymbols;
            return material;
        });

    /// <summary>Starts building the raised symbols' mesh data on the thread pool.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the six symbols in both directions, which <see cref="UnitSymbols"/> caches safely across threads.</para>
    /// <para>When to use: Once, when the kit is made. Nothing is built when <see cref="LookEffect.Symbols"/> is off.</para>
    /// <para>Expected outcome: A task that ends when all twelve are built. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Task StartSymbolDataAsync()
    {
        if (LookSwitches.LaunchedOff(LookEffect.Symbols))
        {
            return Task.FromException(new InvalidOperationException("The raised symbols are switched off."));
        }

        Task task = Task.Run(() =>
        {
            foreach (string name in UnitSymbols.Names)
            {
                _ = UnitSymbols.Mesh(name, false);
                _ = UnitSymbols.Mesh(name, true);
            }
        });
        _ = task.ContinueWith(
            done => GameLog.Error(TaskFaults.CauseOf(done, "The symbol meshes failed"), "The raised symbols could not be built, so the flat pictures stay"),
            TaskContinuationOptions.OnlyOnFaulted);
        return task;
    }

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

    /// <summary>Gives the material of a coin's edge.</summary>
    /// <remarks>
    /// <para>Purpose: The body's color times the vertex shades, unlit like the rest of the coin.</para>
    /// <para>When to use: When a stack takes its look.</para>
    /// <para>Expected outcome: The same material for the same color and opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The body's color.</param>
    /// <param name="alpha">How solid the coin is.</param>
    public StandardMaterial3D EdgeOf(RgbColor color, float alpha) =>
        Cached(_edges, (TokenLayer.ToColor(color), alpha), key =>
        {
            StandardMaterial3D material = Make(key.Item1, key.Item2);
            material.VertexColorUseAsAlbedo = true;
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            return material;
        });

    /// <summary>Gives the material of a coin's stem and the disk at its foot.</summary>
    /// <remarks>
    /// <para>Purpose: The body's color darkened by 45 percent, at the coin's own opacity, so a fading coin and a last-seen marker have a stem of the same strength.</para>
    /// <para>When to use: When a stack takes its look.</para>
    /// <para>Expected outcome: The same material for the same color and opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The body's color.</param>
    /// <param name="alpha">How solid the coin is.</param>
    public StandardMaterial3D StemOf(RgbColor color, float alpha) =>
        Cached(_stems, (TokenLayer.ToColor(color), alpha), key => Make(new Color(key.Item1.R * 0.55f, key.Item1.G * 0.55f, key.Item1.B * 0.55f), key.Item2));

    /// <summary>Builds the mesh of a coin's edge.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the ring from <see cref="CoinEdge"/> into an engine mesh with its shades as vertex colors.</para>
    /// <para>When to use: Once, by the kit.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ArrayMesh BuildEdge()
    {
        var positions = CoinEdge.Positions(TokenPlacement.Radius, TokenPlacement.Thickness / 2.0);
        var shades = CoinEdge.Shades();
        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Color] = shades.Select(shade => new Color((float)shade, (float)shade, (float)shade)).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = CoinEdge.Indices().ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Builds the mesh of the hover outline.</summary>
    /// <remarks>
    /// <para>Purpose: A dark ring and a light ring of 48 segments each, as quads with a flat color each.</para>
    /// <para>When to use: Once, by the kit.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ArrayMesh BuildHoverRing()
    {
        const int segments = 48;
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        (double Inner, double Outer, Color Color)[] bands =
        [
            (HoverOutline.DarkInner, HoverOutline.DarkOuter, new Color(TokenLayer.ToColor(HoverOutline.Dark), (float)HoverOutline.DarkAlpha)),
            (HoverOutline.DarkOuter, HoverOutline.LightOuter, TokenLayer.ToColor(HoverOutline.Light)),
        ];
        foreach ((double inner, double outer, Color color) in bands)
        {
            int first = vertices.Count;
            for (int index = 0; index < segments; index++)
            {
                double angle = index * 2.0 * Math.PI / segments;
                vertices.Add(new Vector3((float)(inner * Radius * Math.Cos(angle)), 0f, (float)(inner * Radius * Math.Sin(angle))));
                vertices.Add(new Vector3((float)(outer * Radius * Math.Cos(angle)), 0f, (float)(outer * Radius * Math.Sin(angle))));
                colors.Add(color);
                colors.Add(color);
            }

            for (int index = 0; index < segments; index++)
            {
                int next = (index + 1) % segments;
                int a = first + (index * 2);
                int b = a + 1;
                int c = first + (next * 2);
                int d = c + 1;
                indices.AddRange([a, b, c, b, d, c]);
            }
        }

        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Builds the mesh of a coin's rounded rim.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the lathe from <see cref="CoinRim"/> into an engine mesh with its normals.</para>
    /// <para>When to use: Once, by the kit.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ArrayMesh BuildBeveledRim()
    {
        var positions = CoinRim.Positions(TokenPlacement.Radius, TokenPlacement.Thickness / 2.0);
        var normals = CoinRim.Normals(TokenPlacement.Radius);
        // The using keeps the array alive through the native call, which reads only its handle: a collection during the call would free it.
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions.Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.Select(normal => new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = CoinRim.Indices().ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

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
    /// <para>Purpose: A solid or see-through material in one color. It is unshaded, so the sun and the sky do not wash a seat's color out and the coin shows the map color of its seat on the screen. Solid parts use a depth pre-pass at the coin's priority, so that the names lie under them.</para>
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
        // A solid part still goes through the transparent pass, with a depth pre-pass, because the names are drawn without a depth test
        // and must lie under the coins.
        Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass,
        RenderPriority = MapDrawOrder.CoinBodies,
    };
}
