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
    /// <summary>The progress after which an arrowhead shows.</summary>
    private const double ArrowAt = 0.95;

    /// <summary>The shader's name for how much of a line shows. One object, because a text would make a new name for every line of every frame.</summary>
    private static readonly StringName Reveal = new("reveal");

    /// <summary>The terrain that carries the lines.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The lines made so far, by what they show.</summary>
    private readonly Dictionary<PlaybackLine, LineNodes> _lines = [];

    /// <summary>The hex outlines made so far.</summary>
    private readonly Dictionary<PlaybackMark, List<Node3D>> _marks = [];

    /// <summary>The materials of the outlines, by kind.</summary>

    /// <summary>The lines shown in the last frame.</summary>
    private readonly List<LineNodes> _shownLines = [];

    /// <summary>The lines of the moment before, kept as a field so that a frame makes no list.</summary>
    private readonly List<LineNodes> _wereShown = [];

    /// <summary>How many lines and marks one frame builds ahead.</summary>
    private const int BuiltAhead = 1;

    /// <summary>The lines that are still to be built.</summary>
    private readonly Queue<PlaybackLine> _nextLines = [];

    /// <summary>The marks that are still to be built.</summary>
    private readonly Queue<PlaybackMark> _nextMarks = [];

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

    /// <summary>Takes what a playback will show, so that it can be built before its stage starts.</summary>
    /// <remarks>
    /// <para>Purpose: A stage with dozens of lines would stop the picture for a moment if its first frame built them all.</para>
    /// <para>When to use: Once, when a playback starts, after <see cref="Clear"/>.</para>
    /// <para>Expected outcome: Each <see cref="Show"/> builds a few of them, hidden. One that is needed earlier is built when it is needed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines, with a progress of 0.</param>
    /// <param name="marks">The marks.</param>
    public void Prepare(ImmutableArray<PlaybackLine> lines, ImmutableArray<PlaybackMark> marks)
    {
        _nextLines.Clear();
        _nextMarks.Clear();
        foreach (PlaybackLine line in lines)
        {
            _nextLines.Enqueue(line);
        }

        foreach (PlaybackMark mark in marks)
        {
            _nextMarks.Enqueue(mark);
        }
    }

    /// <summary>Builds the next few lines and marks, hidden.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads the work over the frames before a stage.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: At most <see cref="BuiltAhead"/> new ones. Those that exist already cost nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void BuildAhead()
    {
        int built = 0;
        while (built < BuiltAhead && _nextLines.TryDequeue(out PlaybackLine? line))
        {
            if (!_lines.ContainsKey(line))
            {
                _lines[line] = BuildLine(line);
                built++;
            }
        }

        while (built < BuiltAhead && _nextMarks.TryDequeue(out PlaybackMark? mark))
        {
            if (!_marks.ContainsKey(mark))
            {
                _marks[mark] = BuildOutline(mark);
                built++;
            }
        }
    }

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
        _wereShown.Clear();
        _wereShown.AddRange(_shownLines);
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

        foreach (LineNodes nodes in _wereShown)
        {
            if (!_shownLines.Contains(nodes))
            {
                nodes.SetVisible(false);
            }
        }

        BuildAhead();
        if (moment.Marks.AsSpan().SequenceEqual(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_shownMarks)))
        {
            return;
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

        foreach (List<Node3D> outline in _marks.Values)
        {
            foreach (Node3D node in outline)
            {
                node.QueueFree();
            }
        }

        _lines.Clear();
        _marks.Clear();
        _nextLines.Clear();
        _nextMarks.Clear();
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
        if (_marks.TryGetValue(mark, out List<Node3D>? nodes))
        {
            foreach (Node3D node in nodes)
            {
                node.Visible = visible;
            }
        }
    }

    /// <summary>Builds the outline of a marked hex.</summary>
    /// <remarks>
    /// <para>Purpose: A picture above the hex: the reference's lightning bolt for a fight, and its X for a loss.</para>
    /// <para>When to use: The first time a mark shows.</para>
    /// <para>Expected outcome: Hidden nodes in the terrain's columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mark">The mark.</param>
    private List<Node3D> BuildOutline(PlaybackMark mark)
    {
        SurfaceFrame frame = _terrain.Ground!.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(mark.Cell));
        bool loss = mark.Kind == PlaybackMarkKind.Loss;
        float size = loss ? 4.2f : 3.6f;
        var sprite = new Sprite3D
        {
            Texture = GD.Load<Texture2D>(loss ? "res://Assets/Marks/x_destroyed.svg" : "res://Assets/Marks/lightning_bolt.svg"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            NoDepthTest = true,
            Transparent = true,
            RenderPriority = MapDrawOrder.Playback,
            PixelSize = size / 256f,
            Position = new Vector3((float)at.X, (float)TokenPlacement.UndersideHeight(_terrain.Ground!, at.X, at.Z) + 4f, (float)at.Z),
            Visible = false,
        };
        _terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X)).AddChild(sprite);
        return [sprite];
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
        RgbColor core = returning && line.Owner is { } owner ? SeatPalettes.Of(owner).Map : ChromeColors.Attack;
        (float Dash, float Gap) pattern = line.Kind switch
        {
            PlaybackLineKind.Launch => OrderLineLook.Dotted,
            PlaybackLineKind.Outbound => OrderLineLook.Dashed,
            PlaybackLineKind.Shot when line.Dashed => OrderLineLook.Dashed,
            _ => OrderLineLook.Solid,
        };
        float speed = pattern.Dash > 0f ? OrderLineLook.FlowSpeed : 0f;
        ImmutableArray<RoutePart> parts = RouteLine.Build(_terrain.Ground!, new[] { line.From, line.To });
        var nodes = new LineNodes();
        double offset = 0.0;
        for (int index = 0; index < parts.Length; index++)
        {
            RoutePart part = parts[index];
            ShaderMaterial casing = OrderLineLook.MaterialOf(OrderLineLook.Casing, OrderLineLook.CasingAlpha, pattern, speed);
            ShaderMaterial body = OrderLineLook.MaterialOf(core, 1f, pattern, speed);
            MeshInstance3D casingNode = OrderLineLook.Attach(_terrain, part, RibbonMeshes.Ribbon(part.Points, OrderLineLook.CasingHalfWidth), casing, 0.0);
            MeshInstance3D bodyNode = OrderLineLook.Attach(_terrain, part, RibbonMeshes.Ribbon(part.Points, OrderLineLook.CoreHalfWidth), body, OrderLineLook.CoreLift);
            MeshInstance3D? head = null;
            if (index == parts.Length - 1)
            {
                head = OrderLineLook.Attach(_terrain, part, OrderLineLook.Arrow(part), OrderLineLook.MaterialOf(core, 1f, OrderLineLook.Solid, 0f), OrderLineLook.ArrowLift);
            }

            nodes.Add(new LinePart(casing, body, [casingNode, bodyNode], head, offset));
            offset += LengthOf(part.Points);
        }

        nodes.Total = offset;
        nodes.SetVisible(false);
        return nodes;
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
                part.Casing.SetShaderParameter(Reveal, local);
                part.Body.SetShaderParameter(Reveal, local);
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
