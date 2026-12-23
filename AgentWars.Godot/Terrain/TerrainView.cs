using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;
using GodotArray = Godot.Collections.Array;

namespace AgentWars.Godot.Terrain;

/// <summary>The raised ground of one map or battle.</summary>
/// <remarks>
/// <para>Purpose: Builds 16 columns of 16 chunks each from a surface. Each column is a <c>Node3D</c> so that anything that stands on it (trees, coins, route ribbons) can be its child and move with it. Each chunk is a plain grid mesh whose vertices the shader raises, and each has a custom box for its raised height range so that it is not culled by mistake. On a wrapping map the columns move by whole world widths to the place nearest the middle of the view, which is endless scrolling with one copy of the world.</para>
/// <para>When to use: Add one under the map view after a load, call <see cref="Build"/> once, then <see cref="PlaceColumns"/> whenever the camera moves and <see cref="SetExaggeration"/> when the relief changes.</para>
/// <para>Expected outcome: The ground is drawn at the frame's world position, centered on the origin.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class TerrainView : Node3D
{
    /// <summary>The number of columns, and of chunks in each column.</summary>
    /// <remarks>
    /// <para>Purpose: The mesh is split 16 by 16, so that Godot can skip the parts that are off the screen.</para>
    /// <para>When to use: By the build.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Split = SurfaceMesh.Chunks;

    /// <summary>The path of the terrain shader.</summary>
    /// <remarks>
    /// <para>Purpose: Where the shader lives in the project.</para>
    /// <para>When to use: By the build.</para>
    /// <para>Expected outcome: A resource path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ShaderPath = "res://Terrain/terrain.gdshader";

    /// <summary>The 16 column nodes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the scroll move each column and lets layers add children.</para>
    /// <para>When to use: By <see cref="PlaceColumns"/> and <see cref="ColumnAt"/>.</para>
    /// <para>Expected outcome: Empty until <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<Node3D> _columns = [];

    /// <summary>The chunk of each column and row, with its vertex range.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="SetExaggeration"/> redo every custom box.</para>
    /// <para>When to use: By the build and by <see cref="SetExaggeration"/>.</para>
    /// <para>Expected outcome: 256 entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<(MeshInstance3D Node, int FirstColumn, int LastColumn, int FirstRow, int LastRow)> _chunks = [];

    /// <summary>The offsets that the columns have now, in world widths.</summary>
    /// <remarks>
    /// <para>Purpose: Columns move only when their offset changes.</para>
    /// <para>When to use: By <see cref="PlaceColumns"/>.</para>
    /// <para>Expected outcome: Zeros after the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly double[] _offsets = new double[Split];

    /// <summary>The material that every chunk shares.</summary>
    /// <remarks>
    /// <para>Purpose: One set of uniforms for the whole ground.</para>
    /// <para>When to use: By the build and the setters.</para>
    /// <para>Expected outcome: Null before the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ShaderMaterial? _material;

    /// <summary>The ground that the view draws.</summary>
    /// <remarks>
    /// <para>Purpose: The same triangles on the CPU, for picking and heights.</para>
    /// <para>When to use: By picking and placement.</para>
    /// <para>Expected outcome: Set by <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DrawnGround? Ground { get; private set; }

    /// <summary>Gives the shared material.</summary>
    /// <remarks>
    /// <para>Purpose: Later layers set their own uniforms on it.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The material, or null before the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ShaderMaterial? Material => _material;

    /// <summary>The materials of the lines that lie on the ground, which share the terrain's numbers.</summary>
    /// <remarks>
    /// <para>Purpose: A number such as the height scale or the pixel size changes while the map is shown, and a line must read the same value as the terrain, or it would float above the ground or have the wrong dashes.</para>
    /// <para>When to use: By <see cref="RegisterLineMaterial"/> and <see cref="SetShared"/>.</para>
    /// <para>Expected outcome: Empty until a line layer registers its materials.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ShaderMaterial> _lineMaterials = [];

    /// <summary>Adds a line material to the ones that follow the terrain's numbers.</summary>
    /// <remarks>
    /// <para>Purpose: The textures are shared objects and follow by themselves, but plain numbers do not.</para>
    /// <para>When to use: Once for each material of a line layer.</para>
    /// <para>Expected outcome: <see cref="SetShared"/> reaches the material from now on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The line's material.</param>
    public void RegisterLineMaterial(ShaderMaterial material)
    {
        _lineMaterials.Add(material);
        ApplyHaze(material);
    }

    /// <summary>The materials of the hints, which take the haze but no other shared number.</summary>
    private readonly List<ShaderMaterial> _hazeMaterials = [];

    /// <summary>The haze's strength and the camera's pose distance, as last set.</summary>
    private (float Strength, float PoseDistance) _haze = (0f, 1f);

    /// <summary>Adds a material that takes the haze.</summary>
    /// <remarks>
    /// <para>Purpose: The hints' material is lit and draws the haze, but follows none of the terrain's other numbers.</para>
    /// <para>When to use: Once for each such material.</para>
    /// <para>Expected outcome: <see cref="SetHaze"/> reaches the material from now on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    public void RegisterHazeMaterial(ShaderMaterial material)
    {
        _hazeMaterials.Add(material);
        ApplyHaze(material);
    }

    /// <summary>Sets the haze on the terrain, the lines and the hints.</summary>
    /// <remarks>
    /// <para>Purpose: The haze is drawn by the map's own shaders and not by the engine's fog, which would also tint the coins and the seat colors.</para>
    /// <para>When to use: Each frame that the camera moved, only when a value changed.</para>
    /// <para>Expected outcome: Every material holds the strength and the pose distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">The strength from <see cref="MapHaze.Strength"/>, or 0 for none.</param>
    /// <param name="poseDistance">The camera's distance from its target.</param>
    public void SetHaze(double strength, double poseDistance)
    {
        _haze = ((float)strength, (float)poseDistance);
        ApplyHaze(_material);
        foreach (ShaderMaterial line in _lineMaterials)
        {
            ApplyHaze(line);
        }

        foreach (ShaderMaterial hint in _hazeMaterials)
        {
            ApplyHaze(hint);
        }
    }

    /// <summary>Gives one material the haze's color, strength and pose distance.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by <see cref="SetHaze"/> and the registration of a new material.</para>
    /// <para>When to use: By them.</para>
    /// <para>Expected outcome: The material holds the haze numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material, or null before the build.</param>
    private void ApplyHaze(ShaderMaterial? material)
    {
        material?.SetShaderParameter("haze_color", SourceColorOf(MapHaze.Color));
        material?.SetShaderParameter("haze_strength", _haze.Strength);
        material?.SetShaderParameter("haze_pose_distance", _haze.PoseDistance);
    }

    /// <summary>Sets a shader number on the terrain and on every registered line material.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the numbers that the terrain and the lines must agree on.</para>
    /// <para>When to use: For a value that changes while the map is shown.</para>
    /// <para>Expected outcome: The terrain's material and every registered one hold the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the shader's uniform.</param>
    /// <param name="value">The value.</param>
    private void SetShared(string name, Variant value)
    {
        _material?.SetShaderParameter(name, value);
        foreach (ShaderMaterial line in _lineMaterials)
        {
            line.SetShaderParameter(name, value);
        }
    }

    /// <summary>Tells the shader how many world units a pixel covers at the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: The dashes of a home line are cut into a whole number of periods of the outline in pixels, so the count must not change from pixel to pixel.</para>
    /// <para>When to use: Each frame that the camera or the window changes.</para>
    /// <para>Expected outcome: The terrain material reads it. Without a call, the shader uses the size at each pixel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unitsPerPixel">World units per pixel at the camera's target.</param>
    public void SetPixelWorld(double unitsPerPixel) => SetShared("pixel_world", (float)unitsPerPixel);

    /// <summary>Whether the coastline is drawn, kept for a repaint.</summary>
    private bool _coastShown;

    /// <summary>Whether <c>effects-off=materials</c> leaves the materials on.</summary>
    private bool _materialsAllowed = true;

    /// <summary>Switches the ground's materials on or off for the camera's distance.</summary>
    /// <remarks>
    /// <para>Purpose: At the widest views the pattern averages to its mean anyway, so it is left out and its noise reads are saved. <c>effects-off=materials</c> keeps it off everywhere.</para>
    /// <para>When to use: When the answer of <see cref="MapLookBands.MaterialsOn"/> changes.</para>
    /// <para>Expected outcome: The shader draws the patterns or the flat colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether the band allows the materials.</param>
    public void SetMaterialsOn(bool on)
    {
        _materialsBand = on;
        _material?.SetShaderParameter("materials_on", on && _materialsAllowed ? 1f : 0f);
    }

    /// <summary>Whether the camera's distance last allowed the materials.</summary>
    private bool _materialsBand = true;

    /// <summary>Follows the MAP EFFECTS rows of the terrain: the shallow water and the ground materials.</summary>
    /// <remarks>
    /// <para>Purpose: A row changed, and the shader only needs a number set again.</para>
    /// <para>When to use: On the main thread, after <see cref="LookSwitches.Changed"/>.</para>
    /// <para>Expected outcome: The shallow band and the materials match the rows. Nothing happens before the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal void ApplySwitches()
    {
        if (_material is null)
        {
            return;
        }

        ApplyShallow();
        _materialsAllowed = LookSwitches.IsOn(LookEffect.Materials);
        SetMaterialsOn(_materialsBand);
    }

    /// <summary>Gives the shader the ground's noise and the materials' numbers.</summary>
    /// <remarks>
    /// <para>Purpose: The cell texture's alpha holds a material code, and the shader reads the pattern, strength and tile lengths for it from arrays. On a map that wraps each tile length is rounded so that the world's width holds a whole number of them. <c>effects-off=materials</c> sets <c>materials_on</c> to 0.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The material uniforms are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    private void SetMaterials(SurfaceFrame frame)
    {
        var image = Image.CreateFromData(GroundDetail.Size, GroundDetail.Size, false, Image.Format.L8, GroundDetail.NoiseTexture());
        image.GenerateMipmaps();
        _material!.SetShaderParameter("ground_detail", ImageTexture.CreateFromImage(image));
        _materialsAllowed = LookSwitches.IsOn(LookEffect.Materials);
        SetMaterialsOn(_materialsBand);
        SetMaterialStrengths(frame);
    }

    /// <summary>Gives the shader the strength and tile length of each ground material.</summary>
    /// <remarks>
    /// <para>Purpose: The strengths belong to the palette in force, so a palette change sets them again without making the noise texture again.</para>
    /// <para>When to use: By <see cref="SetMaterials"/> and <see cref="Repaint"/>.</para>
    /// <para>Expected outcome: The material arrays are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface's frame.</param>
    private void SetMaterialStrengths(SurfaceFrame frame)
    {
        var parameters = new Vector4[9];
        var strengths = new float[9];
        for (int index = 0; index < TerrainMaterials.All.Length; index++)
        {
            TerrainMaterial material = TerrainMaterials.All[index];
            parameters[index + 1] = new Vector4((float)TerrainMaterials.PeriodOf(material, frame.WorldWidth, frame.Wraps), (float)material.Pattern, (float)TerrainMaterials.XPeriodOf(material, frame.WorldWidth, frame.Wraps), 0f);
            strengths[index + 1] = (float)material.Strength;
        }

        _material!.SetShaderParameter("material_params", parameters);
        _material.SetShaderParameter("material_strength", strengths);
    }

    /// <summary>Colors the terrain again from the palette in force.</summary>
    /// <remarks>
    /// <para>Purpose: A palette change reaches the hex edges, the haze, the shallow water, the coastline and the ground materials without loading the map's data again.</para>
    /// <para>When to use: On the main thread, after the palette changed.</para>
    /// <para>Expected outcome: The terrain's material and every registered line and haze material hold the new numbers. Nothing happens before the build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal void Repaint()
    {
        if (_material is null || Ground is null)
        {
            return;
        }

        ApplyHexGrid(_material);
        foreach (ShaderMaterial line in _lineMaterials)
        {
            ApplyHexGrid(line);
        }

        SetHaze(_haze.Strength, _haze.PoseDistance);
        ApplyShallow();
        SetMaterialStrengths(Ground.Surface.Frame);
        ShowCoastline(_coastShown);
    }

    /// <summary>Gives the shader the shallow water's tint and strength.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the build and by <see cref="Repaint"/>.</para>
    /// <para>When to use: By those two.</para>
    /// <para>Expected outcome: The shallow uniforms hold the palette's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ApplyShallow()
    {
        _material!.SetShaderParameter("shore_width", LookSwitches.IsOn(LookEffect.Shallow) ? (float)SeaLook.ShallowWidth : 0f);
        _material.SetShaderParameter("shallow_tint", SourceColorOf(SeaLook.ShallowTint));
        _material.SetShaderParameter("shallow_strength", (float)SeaLook.ShallowStrength);
    }

    /// <summary>Sets how strong the sun's glint on the sea is, and where the sun is.</summary>
    /// <remarks>
    /// <para>Purpose: The glint is a narrow highlight that fades out between 35 and 50 percent of the largest camera distance.</para>
    /// <para>When to use: Each frame that the camera moved, and once with the sun's direction.</para>
    /// <para>Expected outcome: The shader adds the highlight with this strength, or none at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">The strength, from 0 to 1.</param>
    public void SetGlintStrength(double strength) => _material?.SetShaderParameter("glint_strength", (float)strength);

    /// <summary>Sets how strong the waves on the sea are.</summary>
    /// <remarks>
    /// <para>Purpose: Waves show at the closest view only, between 26 and 36 units of camera distance.</para>
    /// <para>When to use: Each frame that the camera moved.</para>
    /// <para>Expected outcome: The shader draws waves of this strength, or none at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">The strength, from 0 to 1.</param>
    public void SetWaveStrength(double strength) => _material?.SetShaderParameter("wave_strength", (float)strength);

    /// <summary>Tells the shader where the sun is.</summary>
    /// <remarks>
    /// <para>Purpose: The glint is the sun's highlight, so the shader needs the direction toward the sun in world space.</para>
    /// <para>When to use: Once, after the build.</para>
    /// <para>Expected outcome: The shader reads the direction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="towardSun">The unit direction from the ground toward the sun.</param>
    public void SetSunDirection(Vector3 towardSun) => _material?.SetShaderParameter("sun_direction", towardSun);

    /// <summary>Gives a material the palette's hex edge colors and opacities.</summary>
    /// <remarks>
    /// <para>Purpose: The thin hex edge is painted by the terrain and by the lines that lie over it, so both must hold the same numbers. The colors are plain shader numbers and not source colors, so they are given as they are.</para>
    /// <para>When to use: For the terrain's material in <see cref="Build"/>, and for each line material when it is made.</para>
    /// <para>Expected outcome: The material holds the four hex grid uniforms of the palette in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The material.</param>
    internal static void ApplyHexGrid(ShaderMaterial material)
    {
        MapPalette palette = MapPaletteChoice.Process.Palette;
        material.SetShaderParameter("grid_opacity", (float)palette.GridOpacity);
        material.SetShaderParameter("grid_opacity_unexplored", (float)palette.GridOpacityUnexplored);
        material.SetShaderParameter("hex_edge_explored", new Vector3((float)palette.HexEdge.R, (float)palette.HexEdge.G, (float)palette.HexEdge.B));
        material.SetShaderParameter("hex_edge_unexplored", new Vector3((float)palette.HexEdgeUnexplored.R, (float)palette.HexEdgeUnexplored.G, (float)palette.HexEdgeUnexplored.B));
    }

    /// <summary>Gives an sRGB color as an engine color for a source color uniform.</summary>
    /// <remarks>
    /// <para>Purpose: A color uniform marked as a source color is converted by the engine, so the value is given in sRGB.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The same color as an engine color, still in sRGB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The sRGB color.</param>
    private static Color SourceColorOf(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>Sets how strong the ripples on the sea are.</summary>
    /// <remarks>
    /// <para>Purpose: The ripples fade out as the camera goes far away.</para>
    /// <para>When to use: Each frame that the camera moved.</para>
    /// <para>Expected outcome: The shader draws ripples of this strength, or none at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strength">The strength from 0 to 1.</param>
    public void SetRippleStrength(double strength) => _material?.SetShaderParameter("ripple_strength", (float)strength);

    /// <summary>Turns the coastline on or off.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic map draws a line where land meets sea, in the style of <see cref="GroundLineStyles"/>. A battle's map has none.</para>
    /// <para>When to use: Once, after the terrain is built.</para>
    /// <para>Expected outcome: The shader draws the coastline under the hex marks, or none when off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">True to draw the coastline.</param>
    public void ShowCoastline(bool shown)
    {
        if (_material is null)
        {
            return;
        }

        _coastShown = shown;
        GroundLineStyle style = GroundLineStyles.Of(GroundLineKind.Coastline);
        _material.SetShaderParameter("coast_on", shown ? 1.0f : 0.0f);
        _material.SetShaderParameter("coast_core", ShaderColor(style.Core, style.CoreOpacity));
        _material.SetShaderParameter("coast_outline", ShaderColor(style.Outline, style.OutlineOpacity));
        _material.SetShaderParameter("coast_widths", new Vector2((float)style.CoreWidth, (float)style.FullWidth));
    }

    /// <summary>Makes a color with an opacity for the shader.</summary>
    /// <remarks>
    /// <para>Purpose: The shader reads the color's bytes as sRGB and the opacity in alpha.</para>
    /// <para>When to use: By <see cref="ShowCoastline"/> and the line materials.</para>
    /// <para>Expected outcome: A color with each channel from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity.</param>
    internal static Color ShaderColor(RgbColor color, double opacity) => new(color.R / 255f, color.G / 255f, color.B / 255f, (float)opacity);

    /// <summary>Makes the texture of the sea's ripples.</summary>
    /// <remarks>
    /// <para>Purpose: The shader reads the same gray noise twice at two scales, which is far cheaper than computing noise for each pixel. The texture has mipmaps, so distant ripples blur out instead of shimmering.</para>
    /// <para>When to use: Once, when the terrain is built.</para>
    /// <para>Expected outcome: A 256 by 256 one-channel texture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImageTexture RippleNoise()
    {
        var image = Image.CreateFromData(SeaRipples.NoiseSize, SeaRipples.NoiseSize, false, Image.Format.L8, SeaRipples.NoiseTexture());
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Builds the columns, chunks and textures.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the textures on the main thread from the worker's images, and the 256 chunk meshes.</para>
    /// <para>When to use: Once, on the main thread, after the load.</para>
    /// <para>Expected outcome: Sixteen column nodes under this node.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="images">The images from the worker.</param>
    /// <param name="ground">The drawn ground.</param>
    internal void Build(TerrainImages images, DrawnGround ground)
    {
        Ground = ground;
        SurfaceFrame frame = ground.Surface.Frame;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        _material.SetShaderParameter("heights", ImageTexture.CreateFromImage(images.Heights));
        _material.SetShaderParameter("cover", ImageTexture.CreateFromImage(images.Cover));
        _material.SetShaderParameter("cell_numbers", ImageTexture.CreateFromImage(images.CellNumbers));
        ApplyHexGrid(_material);
        _material.SetShaderParameter("shore", ImageTexture.CreateFromImage(images.Shore));
        ApplyShallow();
        SetMaterials(frame);
        IReadOnlyList<SeaLook.Wave> waves = SeaLook.Waves(frame.WorldWidth, frame.Wraps);
        string[] waveNames = ["wave_a", "wave_b", "wave_c"];
        for (int index = 0; index < waveNames.Length; index++)
        {
            _material.SetShaderParameter(waveNames[index], new Vector4((float)waves[index].Kx, (float)waves[index].Kz, (float)waves[index].Omega, (float)waves[index].Amplitude));
        }

        SurfaceMesh waveMesh = ground.Mesh;
        double spacing = Math.Max(waveMesh.WorldWidth / waveMesh.Columns, waveMesh.WorldDepth / waveMesh.Rows);
        _material.SetShaderParameter("wave_height_on", SeaLook.WaveHeightOn(spacing) ? 1f : 0f);
        GameLog.Info("Mesh spacing {0:0.000} world units, waves {1}", spacing, SeaLook.WaveHeightOn(spacing) ? "move the vertices" : "tilt the normal only");
        images.Release();
        _material.SetShaderParameter("world_size", new Vector2((float)frame.WorldWidth, (float)frame.WorldDepth));
        _material.SetShaderParameter("wraps", frame.Wraps);
        float[] geometry = CellGeometryTable.Encode(frame, ground.Surface.Cells);
        byte[] geometryBytes = new byte[geometry.Length * sizeof(float)];
        Buffer.BlockCopy(geometry, 0, geometryBytes, 0, geometryBytes.Length);
        _material.SetShaderParameter("cell_geometry", ImageTexture.CreateFromImage(Image.CreateFromData(geometry.Length / 4, 1, false, Image.Format.Rgbaf, geometryBytes)));
        _material.SetShaderParameter("height_scale", (float)(frame.UnitsPerMeter * ground.Exaggeration));
        _material.SetShaderParameter("ripple_noise", RippleNoise());
        SurfaceMesh mesh = ground.Mesh;
        int cellsAcross = mesh.Columns / Split;
        int cellsDown = mesh.Rows / Split;
        for (int column = 0; column < Split; column++)
        {
            var node = new Node3D { Name = $"Column{column}" };
            AddChild(node);
            _columns.Add(node);
            for (int row = 0; row < Split; row++)
            {
                var chunk = new MeshInstance3D
                {
                    Name = $"Chunk{column}_{row}",
                    Mesh = BuildChunk(mesh, column * cellsAcross, row * cellsDown, cellsAcross, cellsDown),
                    MaterialOverride = _material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                node.AddChild(chunk);
                _chunks.Add((chunk, column * cellsAcross, (column + 1) * cellsAcross, row * cellsDown, (row + 1) * cellsDown));
            }
        }

        UpdateBoxes();
    }

    /// <summary>Gives the node of a column.</summary>
    /// <remarks>
    /// <para>Purpose: Trees, coins and ribbons are children of the column they stand on.</para>
    /// <para>When to use: After <see cref="Build"/>.</para>
    /// <para>Expected outcome: The column's node.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the index is not from 0 to 15.</para>
    /// </remarks>
    /// <param name="index">The column index, from the west.</param>
    public Node3D ColumnAt(int index) => _columns[index];

    /// <summary>Changes the relief factor.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the shader's height scale, the CPU ground and every custom box together.</para>
    /// <para>When to use: When the player picks another relief setting.</para>
    /// <para>Expected outcome: The ground is drawn at the new height at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exaggeration">The new factor.</param>
    public void SetExaggeration(double exaggeration)
    {
        if (Ground is null || _material is null)
        {
            return;
        }

        Ground = Ground.WithExaggeration(exaggeration);
        SetShared("height_scale", (float)(Ground.Surface.Frame.UnitsPerMeter * exaggeration));
        UpdateBoxes();
    }

    /// <summary>Copies the present sideways offset of each ground column.</summary>
    /// <remarks>
    /// <para>Purpose: On the global map the columns are moved to lie beside the camera. A name must be placed on the copy of the land that is in view, so the placement asks where each column is now.</para>
    /// <para>When to use: Each time the names are worked out, on the main thread.</para>
    /// <para>Expected outcome: One offset for each column, 0 for a map that does not wrap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double[] ColumnOffsets() => [.. _offsets];

    /// <summary>Moves each column to the copy of the world nearest the middle of the view.</summary>
    /// <remarks>
    /// <para>Purpose: Endless scrolling on a wrapping map. Only the columns whose offset changed move.</para>
    /// <para>When to use: Whenever the camera moves, with the X halfway between the footprint's westernmost and easternmost corner.</para>
    /// <para>Expected outcome: Each column sits at a whole number of world widths from its home. Does nothing on a map that does not wrap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="middleX">The middle of the view.</param>
    public void PlaceColumns(double middleX)
    {
        if (Ground is null || !Ground.Surface.Frame.Wraps)
        {
            return;
        }

        SurfaceFrame frame = Ground.Surface.Frame;
        double columnWidth = frame.WorldWidth / Split;
        for (int index = 0; index < Split; index++)
        {
            double home = (-frame.WorldWidth / 2.0) + ((index + 0.5) * columnWidth);
            double offset = frame.WrapOffset(home, middleX);
            if (offset != _offsets[index])
            {
                _offsets[index] = offset;
                _columns[index].Position = new Vector3((float)offset, 0f, 0f);
            }
        }
    }

    /// <summary>Sets the custom box of every chunk to its raised height range.</summary>
    /// <remarks>
    /// <para>Purpose: The vertex shader raises vertices, so the flat box that the engine derives from the mesh would cull raised ground.</para>
    /// <para>When to use: After the build and after an exaggeration change.</para>
    /// <para>Expected outcome: Each box spans its chunk and its heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void UpdateBoxes()
    {
        if (Ground is null)
        {
            return;
        }

        SurfaceMesh mesh = Ground.Mesh;
        foreach ((MeshInstance3D node, int firstColumn, int lastColumn, int firstRow, int lastRow) in _chunks)
        {
            (double low, double high) = Ground.HeightRange(firstColumn, lastColumn, firstRow, lastRow);
            float x0 = (float)mesh.XAt(firstColumn);
            float z0 = (float)mesh.ZAt(firstRow);
            node.CustomAabb = new Aabb(new Vector3(x0, (float)low - 1f, z0), new Vector3((float)mesh.XAt(lastColumn) - x0, (float)(high - low) + 2f, (float)mesh.ZAt(lastRow) - z0));
        }
    }

    /// <summary>Builds the mesh of one chunk.</summary>
    /// <remarks>
    /// <para>Purpose: A flat grid with texture coordinates. The shader sets the height. Each cell uses the split of <see cref="SurfaceMesh.Triangles"/>.</para>
    /// <para>When to use: By the build.</para>
    /// <para>Expected outcome: A mesh with one surface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The whole mesh's grid.</param>
    /// <param name="firstColumn">The chunk's first grid column.</param>
    /// <param name="firstRow">The chunk's first grid row.</param>
    /// <param name="cellsAcross">The grid cells across the chunk.</param>
    /// <param name="cellsDown">The grid cells down the chunk.</param>
    private static ArrayMesh BuildChunk(SurfaceMesh mesh, int firstColumn, int firstRow, int cellsAcross, int cellsDown)
    {
        int stride = cellsAcross + 1;
        var positions = new Vector3[stride * (cellsDown + 1)];
        var coordinates = new Vector2[positions.Length];
        for (int row = 0; row <= cellsDown; row++)
        {
            for (int column = 0; column <= cellsAcross; column++)
            {
                int index = (row * stride) + column;
                positions[index] = new Vector3((float)mesh.XAt(firstColumn + column), 0f, (float)mesh.ZAt(firstRow + row));
                coordinates[index] = new Vector2((float)(firstColumn + column) / mesh.Columns, (float)(firstRow + row) / mesh.Rows);
            }
        }

        var indices = new int[cellsAcross * cellsDown * 6];
        int next = 0;
        for (int row = 0; row < cellsDown; row++)
        {
            for (int column = 0; column < cellsAcross; column++)
            {
                (int a, int b, int c, int d, int e, int f) = SurfaceMesh.Triangles((row * stride) + column, stride);
                indices[next++] = a;
                indices[next++] = b;
                indices[next++] = c;
                indices[next++] = d;
                indices[next++] = e;
                indices[next++] = f;
            }
        }

        var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions;
        arrays[(int)Mesh.ArrayType.TexUV] = coordinates;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return result;
    }
}
