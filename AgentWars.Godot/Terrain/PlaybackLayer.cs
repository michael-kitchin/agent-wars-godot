using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the flights, shots, launches and combat marks of a playback.</summary>
/// <remarks>
/// <para>Purpose: Gives each line of a playback one ribbon that is built the first time the line shows, and then only grown by a shader value while it runs. Each marked hex has one outline that is shown and hidden. Nothing is made again on later frames.</para>
/// <para>When to use: The match map adds one layer, and calls <see cref="Show"/> each frame of a playback and <see cref="Clear"/> when it ends.</para>
/// <para>Expected outcome: Lines grow from their origin, and marked hexes are outlined in yellow for combat and red for a loss.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlaybackLayer : IGroundLayer
{
    /// <summary>The half width of a line's colored core.</summary>
    private const double CoreHalfWidth = 0.45;

    /// <summary>The half width of a line's light casing.</summary>
    private const double CasingHalfWidth = 0.8;

    /// <summary>The half width of a hex outline.</summary>
    private const double OutlineHalfWidth = 0.6;

    /// <summary>The progress after which an arrowhead shows.</summary>
    private const double ArrowAt = 0.95;

    /// <summary>The terrain that carries the lines.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The line shader that the order layer uses too.</summary>
    private readonly Shader _shader = GD.Load<Shader>("res://Terrain/order_line.gdshader");

    /// <summary>The lines made so far, by what they show.</summary>
    private readonly Dictionary<PlaybackLine, LineNodes> _lines = [];

    /// <summary>The hex outlines made so far.</summary>
    private readonly Dictionary<PlaybackMark, List<MeshInstance3D>> _marks = [];

    /// <summary>The materials of the outlines, by kind.</summary>
    private readonly Dictionary<PlaybackMarkKind, ShaderMaterial> _outlineMaterials = [];

    /// <summary>The lines shown in the last frame.</summary>
    private readonly List<LineNodes> _shownLines = [];

    /// <summary>The outlines shown in the last frame.</summary>
    private readonly List<PlaybackMark> _shownMarks = [];

    /// <summary>Joins the layer to a terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Lines and outlines become children of the terrain's columns.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    public PlaybackLayer(TerrainView terrain) => _terrain = terrain;

    /// <summary>Shows the lines and marks of one moment.</summary>
    /// <remarks>
    /// <para>Purpose: Builds what the moment needs for the first time, grows the lines and hides what is no longer shown.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The lines and the outlines of the moment are visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="moment">The moment.</param>
    public void Show(PlaybackMoment moment)
    {
        foreach (LineNodes nodes in _shownLines)
        {
            nodes.SetVisible(false);
        }

        _shownLines.Clear();
        foreach (PlaybackLine line in moment.Lines)
        {
            PlaybackLine key = line with { Progress = 0.0 };
            if (!_lines.TryGetValue(key, out LineNodes? nodes))
            {
                nodes = BuildLine(key);
                _lines[key] = nodes;
            }

            nodes.Grow(line.Progress);
            _shownLines.Add(nodes);
        }

        foreach (PlaybackMark mark in _shownMarks)
        {
            SetMarkVisible(mark, false);
        }

        _shownMarks.Clear();
        foreach (PlaybackMark mark in moment.Marks)
        {
            if (!_marks.ContainsKey(mark))
            {
                _marks[mark] = BuildOutline(mark);
            }

            SetMarkVisible(mark, true);
            _shownMarks.Add(mark);
        }
    }

    /// <summary>Removes every line and outline.</summary>
    /// <remarks>
    /// <para>Purpose: Frees the nodes when a playback ends.</para>
    /// <para>When to use: When a playback ends, and when the relief changes.</para>
    /// <para>Expected outcome: The layer is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        foreach (LineNodes nodes in _lines.Values)
        {
            nodes.Free();
        }

        foreach (List<MeshInstance3D> outline in _marks.Values)
        {
            foreach (MeshInstance3D node in outline)
            {
                node.QueueFree();
            }
        }

        _lines.Clear();
        _marks.Clear();
        _shownLines.Clear();
        _shownMarks.Clear();
    }

    /// <summary>Drops what was built for the old ground.</summary>
    /// <remarks>
    /// <para>Purpose: Ribbons follow the heights, so a change of relief needs new ones. They are made again the next frame.</para>
    /// <para>When to use: Called by the terrain when the relief changes.</para>
    /// <para>Expected outcome: The layer is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The new ground.</param>
    public void Refresh(DrawnGround ground) => Clear();

    /// <summary>Shows or hides the outline of a mark.</summary>
    /// <remarks>
    /// <para>Purpose: Outlines are made once and then only shown or hidden.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The outline's nodes change visibility.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The mark.</param>
    /// <param name="visible">Whether it shows.</param>
    private void SetMarkVisible(PlaybackMark mark, bool visible)
    {
        if (_marks.TryGetValue(mark, out List<MeshInstance3D>? nodes))
        {
            foreach (MeshInstance3D node in nodes)
            {
                node.Visible = visible;
            }
        }
    }

    /// <summary>Builds the outline of a marked hex.</summary>
    /// <remarks>
    /// <para>Purpose: A closed ribbon along the hex's boundary, in yellow or red.</para>
    /// <para>When to use: The first time a mark shows.</para>
    /// <para>Expected outcome: Hidden nodes in the terrain's columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The mark.</param>
    private List<MeshInstance3D> BuildOutline(PlaybackMark mark)
    {
        ImmutableArray<LatLng> ring = HexGrid.Boundary(mark.Cell);
        List<LatLng> loop = [.. ring, ring[0]];
        if (!_outlineMaterials.TryGetValue(mark.Kind, out ShaderMaterial? material))
        {
            material = MaterialOf(mark.Kind == PlaybackMarkKind.Loss ? ChromeColors.Loss : ChromeColors.Combat, 0.9f, 0f, 0f, 1);
            _outlineMaterials[mark.Kind] = material;
        }

        List<MeshInstance3D> nodes = [];
        foreach (RoutePart part in RouteLine.Build(_terrain.Ground!, loop))
        {
            MeshInstance3D node = Node(part, RibbonMeshes.Ribbon(part.Points, OutlineHalfWidth), material, 0.15);
            node.Visible = false;
            nodes.Add(node);
        }

        return nodes;
    }

    /// <summary>Builds the ribbons of a line.</summary>
    /// <remarks>
    /// <para>Purpose: A casing and a core for each part, and an arrowhead on the last part, in the look of the line's kind.</para>
    /// <para>When to use: The first time a line shows.</para>
    /// <para>Expected outcome: Hidden nodes that grow with <see cref="LineNodes.Grow"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line, with progress 0.</param>
    private LineNodes BuildLine(PlaybackLine line)
    {
        bool returning = line.Kind == PlaybackLineKind.Return;
        RgbColor core = returning && line.Owner is { } owner ? SeatPalettes.Of(owner).Bar : ChromeColors.Attack;
        (float dash, float gap) = line.Kind switch
        {
            PlaybackLineKind.Launch => (0.7f, 1.3f),
            PlaybackLineKind.Outbound => (2.4f, 1.8f),
            PlaybackLineKind.Shot when line.Dashed => (2.4f, 1.8f),
            _ => (0f, 0f),
        };
        ImmutableArray<RoutePart> parts = RouteLine.Build(_terrain.Ground!, new[] { line.From, line.To });
        var nodes = new LineNodes();
        double offset = 0.0;
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            ShaderMaterial casing = MaterialOf(new RgbColor(235, 238, 242), 0.9f, dash, gap, 2);
            ShaderMaterial body = MaterialOf(core, 1f, dash, gap, 2);
            MeshInstance3D casingNode = Node(part, RibbonMeshes.Ribbon(part.Points, CasingHalfWidth), casing, 0.0);
            MeshInstance3D bodyNode = Node(part, RibbonMeshes.Ribbon(part.Points, CoreHalfWidth), body, 0.05);
            MeshInstance3D? head = null;
            if (index == parts.Length - 1)
            {
                head = Node(part, RibbonMeshes.Arrow(part.Points, 2.2, 1.2), MaterialOf(core, 1f, 0f, 0f, 2), 0.1);
            }

            nodes.Add(new LinePart(casing, body, [casingNode, bodyNode], head, offset));
            offset += LengthOf(part.Points);
        }

        nodes.Total = offset;
        nodes.SetVisible(false);
        return nodes;
    }

    /// <summary>Makes a hidden node for one part of a line.</summary>
    /// <remarks>
    /// <para>Purpose: Attaches a ribbon to the column that its part lies in.</para>
    /// <para>When to use: By the build methods.</para>
    /// <para>Expected outcome: A node in the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The part.</param>
    /// <param name="mesh">The ribbon.</param>
    /// <param name="material">The material.</param>
    /// <param name="lift">The height above the ribbon's own.</param>
    private MeshInstance3D Node(RoutePart part, ArrayMesh mesh, ShaderMaterial material, double lift)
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
        return node;
    }

    /// <summary>Gives the length of a polyline on the ground.</summary>
    /// <remarks>
    /// <para>Purpose: The shader reveals a line by its length, so each part needs where it starts.</para>
    /// <para>When to use: By <see cref="BuildLine"/>.</para>
    /// <para>Expected outcome: The length in world units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points.</param>
    private static double LengthOf(ImmutableArray<(double X, double Y, double Z)> points)
    {
        double length = 0.0;
        for (int index = 1; index < points.Length; index++)
        {
            length += Math.Sqrt(Math.Pow(points[index].X - points[index - 1].X, 2) + Math.Pow(points[index].Z - points[index - 1].Z, 2));
        }

        return length;
    }

    /// <summary>Makes a line material that this layer owns.</summary>
    /// <remarks>
    /// <para>Purpose: Each line has its own, because each grows by its own amount. The outlines share one by kind.</para>
    /// <para>When to use: By the build methods.</para>
    /// <para>Expected outcome: A material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="alpha">The opacity.</param>
    /// <param name="dash">The dash length, or 0 for solid.</param>
    /// <param name="gap">The gap length.</param>
    /// <param name="priority">The render priority.</param>
    private ShaderMaterial MaterialOf(RgbColor color, float alpha, float dash, float gap, int priority)
    {
        var material = new ShaderMaterial { Shader = _shader, RenderPriority = priority };
        material.SetShaderParameter("line_color", new Color(color.R / 255f, color.G / 255f, color.B / 255f, alpha));
        material.SetShaderParameter("dash", dash);
        material.SetShaderParameter("gap", gap);
        material.SetShaderParameter("speed", dash > 0f ? 3f : 0f);
        return material;
    }

    /// <summary>One part of a line that crosses a column edge.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the materials and nodes of a part, and where it starts along the line.</para>
    /// <para>When to use: Only by <see cref="LineNodes"/>.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Casing">The casing's material.</param>
    /// <param name="Body">The core's material.</param>
    /// <param name="Ribbons">The casing and core nodes.</param>
    /// <param name="Head">The arrowhead, or null.</param>
    /// <param name="Offset">The length of the line before this part.</param>
    private sealed record LinePart(ShaderMaterial Casing, ShaderMaterial Body, MeshInstance3D[] Ribbons, MeshInstance3D? Head, double Offset);

    /// <summary>The nodes of one line.</summary>
    /// <remarks>
    /// <para>Purpose: Grows, shows and frees a line.</para>
    /// <para>When to use: Only by <see cref="PlaybackLayer"/>.</para>
    /// <para>Expected outcome: A line that is drawn up to its progress.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class LineNodes
    {
        /// <summary>The parts, from the origin on.</summary>
        private readonly List<LinePart> _parts = [];

        /// <summary>The line's whole length.</summary>
        public double Total { get; set; }

        /// <summary>Adds a part.</summary>
        /// <remarks>
        /// <para>Purpose: Collects parts while the line is built.</para>
        /// <para>When to use: By <see cref="BuildLine"/>.</para>
        /// <para>Expected outcome: The part is kept.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="part">The part.</param>
        public void Add(LinePart part) => _parts.Add(part);

        /// <summary>Shows the line, drawn up to a progress.</summary>
        /// <remarks>
        /// <para>Purpose: Raises the reveal length of each part, and shows the head near the end.</para>
        /// <para>When to use: Every frame that the line is on.</para>
        /// <para>Expected outcome: The line is visible.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="progress">How far it has grown, from 0 to 1.</param>
        public void Grow(double progress)
        {
            SetVisible(true);
            double reveal = Math.Clamp(progress, 0.0, 1.0) * Total;
            foreach (LinePart part in _parts)
            {
                float local = (float)(reveal - part.Offset);
                part.Casing.SetShaderParameter("reveal", local);
                part.Body.SetShaderParameter("reveal", local);
                if (part.Head is not null)
                {
                    part.Head.Visible = progress >= ArrowAt;
                }
            }
        }

        /// <summary>Shows or hides every node of the line.</summary>
        /// <remarks>
        /// <para>Purpose: A line that is not in the moment is hidden, not freed.</para>
        /// <para>When to use: By <see cref="Grow"/> and the layer.</para>
        /// <para>Expected outcome: The ribbons change visibility. The head also needs its progress.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="visible">Whether it shows.</param>
        public void SetVisible(bool visible)
        {
            foreach (LinePart part in _parts)
            {
                foreach (MeshInstance3D ribbon in part.Ribbons)
                {
                    ribbon.Visible = visible;
                }

                if (!visible && part.Head is not null)
                {
                    part.Head.Visible = false;
                }
            }
        }

        /// <summary>Frees every node.</summary>
        /// <remarks>
        /// <para>Purpose: Ends the line.</para>
        /// <para>When to use: When the layer is cleared.</para>
        /// <para>Expected outcome: The nodes are queued for freeing.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public void Free()
        {
            foreach (LinePart part in _parts)
            {
                foreach (MeshInstance3D ribbon in part.Ribbons)
                {
                    ribbon.QueueFree();
                }

                part.Head?.QueueFree();
            }
        }
    }
}
