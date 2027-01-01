using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The combat and loss marks of a playback: the reference's lightning bolt and X, with a pop-in, a flash and a pulse.</summary>
/// <remarks>
/// <para>Purpose: Builds each mark's picture and a soft glow behind it once, shows the marks of a moment, and sets their scale and glow from <see cref="MarkMotion"/> each frame while they show. With <see cref="LookEffect.MarkMotion"/> off the marks show at scale 1 with no glow, as the reference's do.</para>
/// <para>When to use: One for a <see cref="PlaybackLayer"/>, which gives it the playback's marks.</para>
/// <para>Expected outcome: The marks of the moment are visible and move. Nothing is made while a playback runs, except one mark's nodes in a frame that needs it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CombatMarks
{
    /// <summary>The nodes of one mark.</summary>
    /// <param name="Sprite">The picture.</param>
    /// <param name="Glow">The soft glow behind it, or null when the motion is off.</param>
    /// <param name="GlowMaterial">The glow's own material, whose opacity follows the flash.</param>
    private sealed record MarkNodes(Sprite3D Sprite, MeshInstance3D? Glow, StandardMaterial3D? GlowMaterial)
    {
        /// <summary>The time the mark first showed, in milliseconds of the engine's clock.</summary>
        public ulong ShownAtMs { get; set; }
    }

    /// <summary>How much larger than the picture the glow is.</summary>
    private const float GlowSize = 1.6f;

    /// <summary>The soft white glow's picture: white in the middle, clear at the edge.</summary>
    private static readonly Lazy<GradientTexture2D> GlowTexture = new(() =>
    {
        var gradient = new Gradient { Offsets = [0f, 1f], Colors = [new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f)] };
        var texture = new GradientTexture2D
        {
            Gradient = gradient,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = 128,
            Height = 128,
        };
        GC.KeepAlive(gradient);
        return texture;
    });

    /// <summary>The terrain that the marks stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The nodes of each mark built so far.</summary>
    private readonly Dictionary<PlaybackMark, MarkNodes> _nodes = [];

    /// <summary>The marks of the playback that are not built yet, in the order they show.</summary>
    private readonly Queue<PlaybackMark> _next = [];

    /// <summary>The marks that show now.</summary>
    private readonly List<PlaybackMark> _shown = [];

    /// <summary>Whether the marks move.</summary>
    private static bool Moves => LookSwitches.IsOn(LookEffect.MarkMotion);

    /// <summary>Joins the marks to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Marks become children of the terrain's columns.</para>
    /// <para>When to use: Once, by the playback layer.</para>
    /// <para>Expected outcome: No marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    public CombatMarks(TerrainView terrain) => _terrain = terrain;

    /// <summary>Lists the marks of a playback so they are built ahead.</summary>
    /// <remarks>
    /// <para>Purpose: A mark is built before it first shows, one in a frame.</para>
    /// <para>When to use: When a playback is prepared.</para>
    /// <para>Expected outcome: The queue holds the marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks, in the order they show.</param>
    public void Prepare(ImmutableArray<PlaybackMark> marks)
    {
        _next.Clear();
        foreach (PlaybackMark mark in marks)
        {
            _next.Enqueue(mark);
        }
    }

    /// <summary>Builds the next mark that is not built yet.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads the building over the frames before the marks show.</para>
    /// <para>When to use: By the playback layer, in its build-ahead.</para>
    /// <para>Expected outcome: True when a mark was built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BuildNext()
    {
        while (_next.TryDequeue(out PlaybackMark? mark))
        {
            if (!_nodes.ContainsKey(mark))
            {
                _nodes[mark] = Build(mark);
                return true;
            }
        }

        return false;
    }

    /// <summary>Shows the marks of a moment and moves them.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the marks that are gone, shows the new ones and notes when they first showed, and sets each shown mark's scale and glow. A mark that stays shown keeps its clock, so it does not pop in again when another mark comes or goes.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The marks of the moment are visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks of the moment.</param>
    public void Show(ImmutableArray<PlaybackMark> marks)
    {
        if (!marks.AsSpan().SequenceEqual(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_shown)))
        {
            foreach (PlaybackMark mark in _shown)
            {
                if (!marks.Contains(mark))
                {
                    SetVisible(mark, false);
                }
            }

            ulong now = Time.GetTicksMsec();
            foreach (PlaybackMark mark in marks)
            {
                if (!_nodes.TryGetValue(mark, out MarkNodes? nodes))
                {
                    nodes = Build(mark);
                    _nodes[mark] = nodes;
                }

                if (!_shown.Contains(mark))
                {
                    nodes.ShownAtMs = now;
                    SetVisible(mark, true);
                }
            }

            _shown.Clear();
            _shown.AddRange(marks);
        }

        if (!Moves)
        {
            return;
        }

        ulong clock = Time.GetTicksMsec();
        foreach (PlaybackMark mark in _shown)
        {
            MarkNodes nodes = _nodes[mark];
            double seconds = (clock - nodes.ShownAtMs) / 1000.0;
            bool still = Chrome.MotionSetting.Reduced;
            float scale = still ? 1f : (float)MarkMotion.Scale(seconds);
            nodes.Sprite.Scale = new Vector3(scale, scale, scale);
            if (nodes.Glow is not null && nodes.GlowMaterial is not null)
            {
                nodes.Glow.Scale = new Vector3(scale, scale, scale);
                nodes.GlowMaterial.AlbedoColor = new Color(1f, 1f, 1f, still ? 0f : (float)MarkMotion.FlashAlpha(seconds));
            }
        }
    }

    /// <summary>Removes every mark.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the nodes when a playback ends or the relief changes.</para>
    /// <para>When to use: By <see cref="PlaybackLayer.Clear"/>.</para>
    /// <para>Expected outcome: No marks and nothing queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        foreach (MarkNodes nodes in _nodes.Values)
        {
            nodes.Sprite.QueueFree();
            nodes.Glow?.QueueFree();
        }

        _nodes.Clear();
        _next.Clear();
        _shown.Clear();
    }

    /// <summary>Shows or hides the nodes of a mark.</summary>
    /// <remarks>
    /// <para>Purpose: Nodes are made once and then only shown or hidden.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The picture and the glow change visibility.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The mark.</param>
    /// <param name="visible">Whether it shows.</param>
    private void SetVisible(PlaybackMark mark, bool visible)
    {
        if (_nodes.TryGetValue(mark, out MarkNodes? nodes))
        {
            nodes.Sprite.Visible = visible;
            if (nodes.Glow is not null)
            {
                nodes.Glow.Visible = visible;
            }
        }
    }

    /// <summary>Builds the nodes of a marked hex.</summary>
    /// <remarks>
    /// <para>Purpose: A picture above the hex: the reference's lightning bolt for a fight and its X for a loss, with a glow behind it that flashes when the mark pops in.</para>
    /// <para>When to use: Before a mark first shows.</para>
    /// <para>Expected outcome: Hidden nodes in the terrain's columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The mark.</param>
    private MarkNodes Build(PlaybackMark mark)
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(mark.Cell));
        bool loss = mark.Kind == PlaybackMarkKind.Loss;
        float size = loss ? 4.2f : 3.6f;
        var place = new Vector3((float)at.X, (float)PieceGeometry.UndersideHeight(_terrain.Ground!.HeightAt(at.X, at.Z)) + 4f, (float)at.Z);
        var sprite = new Sprite3D
        {
            Texture = KeptResources.Load<Texture2D>(loss ? "res://Assets/Marks/x_destroyed.svg" : "res://Assets/Marks/lightning_bolt.svg"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            NoDepthTest = true,
            Transparent = true,
            RenderPriority = MapDrawOrder.Playback,
            PixelSize = size / 256f,
            Position = place,
            Visible = false,
        };
        Node3D column = _terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        column.AddChild(sprite);
        if (!Moves)
        {
            return new MarkNodes(sprite, null, null);
        }

        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            BillboardKeepScale = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            NoDepthTest = true,
            AlbedoTexture = GlowTexture.Value,
            AlbedoColor = new Color(1f, 1f, 1f, 0f),
            RenderPriority = MapDrawOrder.PlaybackGlow,
        };
        var quad = new QuadMesh { Size = new Vector2(size * GlowSize, size * GlowSize) };
        var glow = new MeshInstance3D
        {
            Mesh = quad,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = place,
            Visible = false,
        };
        GC.KeepAlive(quad);
        column.AddChild(glow);
        return new MarkNodes(sprite, glow, material);
    }
}
