using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Stands the build panels on their hexes.</summary>
/// <remarks>
/// <para>Purpose: One panel on each hex with a production label or a build marker, in every mode that shows the world map. Panels stand on the side of their hex toward the camera and turn with it. Only those in view have nodes, and a panel that offers nothing shows only where its hex is wide enough on the screen for the label it replaces, so that holding T on a whole world adds no thousands of panels.</para>
/// <para>When to use: The match map makes one. The map inspection gives it the overlays and follows the camera, and the build markers give it the offers.</para>
/// <para>Expected outcome: Panels on the terrain columns, the boxes they cover on the screen for the place names, and answers to where a press lands.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BuildPanelLayer : IGroundLayer
{
    /// <summary>The narrowest hex, in pixels, that shows a panel which offers nothing.</summary>
    private const double MinSpanPx = 30.0;

    /// <summary>The most panels made in one frame, so that pressing T does not stall it.</summary>
    private const int NewPerFrame = 30;

    /// <summary>The fewest frames between two sends of the boxes.</summary>
    private const int BoxGapFrames = 6;

    /// <summary>The grid that box positions are rounded to, in pixels, so a slow drift is not a change.</summary>
    private const float BoxGrid = 4f;

    /// <summary>The built terrain, whose columns hold the panels.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The meshes and materials that every panel shares.</summary>
    private readonly BuildPanelKit _kit;

    /// <summary>Every panel node made so far, standing or hidden for reuse.</summary>
    private readonly List<BuildPanel3D> _pool = [];

    /// <summary>The panels on show, by hex.</summary>
    private readonly Dictionary<HexCell, Standing> _standing = [];

    /// <summary>The overlays of the view on screen, which give the labels.</summary>
    private ImmutableArray<HexOverlay> _overlays = [];

    /// <summary>The hexes that offer a build or a hire.</summary>
    private ImmutableArray<BuildMarker> _markers = [];

    /// <summary>The panels of the labels and markers joined, at every zoom.</summary>
    private ImmutableArray<BuildPanel> _panels = [];

    /// <summary>The viewer's side color, which fills an offering panel.</summary>
    private Color _side = Colors.Black;

    /// <summary>Counts the changes of panels, color and ground, so that the panels are stood again.</summary>
    private int _version;

    /// <summary>The pose, window size and version that the panels were last stood for.</summary>
    private (CameraPose Pose, Vector2 Window, int Version) _last;

    /// <summary>Whether every wanted panel stood last time, which is false while new nodes are still being made.</summary>
    private bool _laid;

    /// <summary>The boxes last sent to the place names.</summary>
    private PlaceNameBox[] _sentBoxes = [];

    /// <summary>The frames since the boxes were last sent.</summary>
    private int _framesSinceSent = BoxGapFrames;

    /// <summary>The hexes whose panel offers something, which show at every zoom.</summary>
    private HashSet<HexCell> _offered = [];

    /// <summary>The hexes last told to the glyphs.</summary>
    private HashSet<HexCell> _laidCells = [];

    /// <summary>The camera's turn last told to the glyphs, or null before the first time.</summary>
    private double? _laidYaw;

    /// <summary>Creates the layer.</summary>
    /// <param name="terrain">The built terrain.</param>
    public BuildPanelLayer(TerrainView terrain)
    {
        _terrain = terrain;
        _kit = new BuildPanelKit(terrain.Weather);
    }

    /// <summary>A panel that stands on a hex, with the face that presses and boxes use.</summary>
    private readonly record struct Standing(BuildPanel3D Node, ImmutableArray<(double X, double Y, double Z)> Face);

    /// <summary>Takes the screen boxes of the panels, for the place names to keep clear of.</summary>
    public Action<IReadOnlyList<PlaceNameBox>>? Reserved { get; set; }

    /// <summary>Told which hexes have a panel and how the camera is turned, when either may have changed, so that glyphs can move off.</summary>
    public Action<IReadOnlySet<HexCell>, double>? Laid { get; set; }

    /// <summary>Sets the viewer's side color, which fills the panels that offer something.</summary>
    /// <param name="side">The color.</param>
    public void SetSide(Color side)
    {
        if (_side != side)
        {
            _side = side;
            _version++;
        }
    }

    /// <summary>Sets the overlays of the view on screen.</summary>
    /// <param name="overlays">The overlays.</param>
    public void SetOverlays(ImmutableArray<HexOverlay> overlays)
    {
        _overlays = overlays;
        Join();
    }

    /// <summary>Sets every hex that offers a build or a hire.</summary>
    /// <param name="markers">The markers.</param>
    public void SetMarkers(ImmutableArray<BuildMarker> markers)
    {
        _markers = markers;
        Join();
    }

    /// <summary>Stands the panels on new ground.</summary>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground) => _version++;

    /// <summary>Follows the camera: stands the panels in view and reports their boxes.</summary>
    /// <param name="camera">The camera.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's width over its height.</param>
    public void Update(Camera3D camera, CameraPose pose, double aspect)
    {
        Vector2 window = camera.GetViewport().GetVisibleRect().Size;
        if (!_laid || _last != (pose, window, _version))
        {
            _last = (pose, window, _version);
            _laid = true;
            Stand(camera, pose, aspect);
        }

        SendBoxes(camera);
    }

    /// <summary>Gives the nearest panel that a ray meets, black ones included.</summary>
    /// <param name="ray">The ray from the camera.</param>
    public (HexCell Cell, double Distance)? Pick(GroundRayStart ray)
    {
        (HexCell Cell, double Distance)? best = null;
        foreach ((HexCell cell, Standing standing) in _standing)
        {
            if (PanelPick.Hit(ray, Shifted(standing)) is double distance && (best is null || distance < best.Value.Distance))
            {
                best = (cell, distance);
            }
        }

        return best;
    }

    /// <summary>Gives the box that a hex's face covers on the screen.</summary>
    /// <param name="cell">The hex.</param>
    /// <param name="camera">The camera.</param>
    /// <returns>The box, or null when the hex shows no panel or it is behind the camera.</returns>
    public Rect2? ScreenBox(HexCell cell, Camera3D camera) =>
        _standing.TryGetValue(cell, out Standing standing) ? BoxOf(standing, camera) : null;

    /// <summary>Gives the box that a standing panel's face covers on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The buttons and the place names use the projected face.</para>
    /// <para>When to use: For a panel that stands.</para>
    /// <para>Expected outcome: The box round the face's corners, or null when a corner is behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standing">The panel.</param>
    /// <param name="camera">The camera.</param>
    /// <returns>The box, or null.</returns>
    private static Rect2? BoxOf(Standing standing, Camera3D camera)
    {
        Rect2? box = null;
        foreach ((double x, double y, double z) in Shifted(standing))
        {
            var corner = new Vector3((float)x, (float)y, (float)z);
            if (camera.IsPositionBehind(corner))
            {
                return null;
            }

            Vector2 at = camera.UnprojectPosition(corner);
            box = box is { } made ? made.Expand(at) : new Rect2(at, Vector2.Zero);
        }

        return box;
    }

    /// <summary>The face in the world, moved with its terrain column.</summary>
    private static ImmutableArray<(double X, double Y, double Z)> Shifted(Standing standing)
    {
        double shift = standing.Node.Root.GetParent<Node3D>().Position.X;
        return shift == 0.0 ? standing.Face : [.. standing.Face.Select(corner => (corner.X + shift, corner.Y, corner.Z))];
    }

    /// <summary>Joins the labels and the markers into the panels, and counts a change.</summary>
    /// <remarks>
    /// <para>Purpose: The panels are made again only when the labels or the offers changed.</para>
    /// <para>When to use: When the overlays or the markers are set.</para>
    /// <para>Expected outcome: The panels and the hexes that offer something are current, and a change raises the version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Join()
    {
        ImmutableArray<BuildPanel> joined = BuildPanels.Of(_overlays, _markers);
        if (!joined.SequenceEqual(_panels))
        {
            _panels = joined;
            _offered = [.. joined.Where(panel => panel.Offered).Select(panel => panel.Cell)];
            _version++;
        }
    }

    /// <summary>Lists the panels in view with their places and columns.</summary>
    private List<(BuildPanel Panel, PanelPlace Place, int Column)> Wanted(Camera3D camera, CameraPose pose, double aspect)
    {
        DrawnGround ground = _terrain.Ground!;
        SurfaceFrame frame = ground.Surface.Frame;
        ImmutableArray<(double X, double Z)> corners = CameraFootprint.Corners(pose, aspect);
        double margin = pose.Distance * 0.1;
        (double minX, double maxX) = (corners.Min(corner => corner.X) - margin, corners.Max(corner => corner.X) + margin);
        (double minZ, double maxZ) = (corners.Min(corner => corner.Z) - margin, corners.Max(corner => corner.Z) + margin);
        double worldPerPixel = 2.0 * Math.Tan(Mathf.DegToRad(camera.Fov) / 2.0) / Math.Max(1.0, camera.GetViewport().GetVisibleRect().Size.Y);
        Vector3 origin = camera.GlobalPosition;
        Vector3 forward = -camera.GlobalTransform.Basis.Z;

        List<(BuildPanel Panel, PanelPlace Place, int Column)> wanted = [];
        foreach (BuildPanel panel in _panels)
        {
            (WorldPoint center, double span) = HexSpan.Of(frame, panel.Cell);
            int column = TerrainColumns.IndexOf(frame, center.X);
            double shifted = center.X + _terrain.ColumnAt(column).Position.X;
            if (shifted < minX || shifted > maxX || center.Z < minZ || center.Z > maxZ)
            {
                continue;
            }

            if (!panel.Offered)
            {
                var at = new Vector3((float)shifted, (float)ground.HeightAt(center.X, center.Z), (float)center.Z);
                double depth = (at - origin).Dot(forward);
                if (depth <= 0.0 || span / (worldPerPixel * depth) < MinSpanPx)
                {
                    continue;
                }
            }

            wanted.Add((panel, PanelGeometry.Place(center.X, center.Z, pose.RotationDegrees), column));
        }

        return wanted;
    }

    /// <summary>Stands the panels in view and hides the others.</summary>
    /// <remarks>
    /// <para>Purpose: A node stays with its hex, free nodes are reused, and at most a few are made in one frame.</para>
    /// <para>When to use: When the pose, the window or the panels changed.</para>
    /// <para>Expected outcome: The panels in view stand, with their faces kept for presses and boxes, and the glyphs are told.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="camera">The camera.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The view's width over its height.</param>
    private void Stand(Camera3D camera, CameraPose pose, double aspect)
    {
        DrawnGround ground = _terrain.Ground!;
        List<(BuildPanel Panel, PanelPlace Place, int Column)> wanted = Wanted(camera, pose, aspect);

        // A node stays with its hex, so a pan refills nothing.
        HashSet<HexCell> cells = [.. wanted.Select(entry => entry.Panel.Cell)];
        Dictionary<HexCell, Standing> before = new(_standing);
        Stack<BuildPanel3D> free = new(_pool.Except(before.Where(pair => cells.Contains(pair.Key)).Select(pair => pair.Value.Node)));
        _standing.Clear();
        int made = 0;
        foreach ((BuildPanel panel, PanelPlace place, int column) in wanted)
        {
            BuildPanel3D? node = before.TryGetValue(panel.Cell, out Standing kept) ? kept.Node : free.Count > 0 ? free.Pop() : null;
            if (node is null)
            {
                if (made++ >= NewPerFrame)
                {
                    _laid = false;
                    continue;
                }

                node = new BuildPanel3D(_kit);
                _pool.Add(node);
            }

            Node3D parent = _terrain.ColumnAt(column);
            if (node.Root.GetParent() != parent)
            {
                node.Root.GetParent()?.RemoveChild(node.Root);
                parent.AddChild(node.Root);
            }

            node.Set(_kit, panel, _side);
            double height = ground.HeightAt(place.X, place.Z);
            node.Root.Position = new Vector3((float)place.X, (float)height, (float)place.Z);
            node.Root.Rotation = new Vector3(0f, Mathf.DegToRad((float)PieceGeometry.Yaw(place.YawDegrees)), 0f);
            node.Root.Visible = true;
            _standing[panel.Cell] = new Standing(node, PanelGeometry.FaceCorners(place, height));
        }

        foreach (BuildPanel3D node in free)
        {
            node.Root.Visible = false;
        }

        TellLaid(pose.RotationDegrees);
    }

    /// <summary>Tells the glyphs which hexes have a panel, when that or the camera's turn changed.</summary>
    /// <remarks>
    /// <para>Purpose: A pan or a zoom changes neither in most frames, so no set is made and no glyph moves then. A hex counts when its panel offers something, which shows at every zoom, or when its panel stands now.</para>
    /// <para>When to use: After the panels are stood.</para>
    /// <para>Expected outcome: <see cref="Laid"/> is raised with a new set only on a change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yaw">The camera's turn in degrees.</param>
    private void TellLaid(double yaw)
    {
        if (Laid is null)
        {
            return;
        }

        int count = _offered.Count;
        bool same = _laidYaw == yaw && _offered.IsSubsetOf(_laidCells);
        foreach (HexCell cell in _standing.Keys)
        {
            if (!_offered.Contains(cell))
            {
                count++;
                same &= _laidCells.Contains(cell);
            }
        }

        if (same && count == _laidCells.Count)
        {
            return;
        }

        _laidYaw = yaw;
        _laidCells = [.. _offered, .. _standing.Keys];
        Laid(_laidCells, yaw);
    }

    /// <summary>Sends the panels' boxes when they changed and the gap has passed, black panels included.</summary>
    private void SendBoxes(Camera3D camera)
    {
        if (Reserved is null || ++_framesSinceSent < BoxGapFrames)
        {
            return;
        }

        List<PlaceNameBox> boxes = [];
        foreach (Standing standing in _standing.Values)
        {
            if (BoxOf(standing, camera) is { } box)
            {
                Vector2 middle = box.GetCenter();
                boxes.Add(new PlaceNameBox(Math.Round(middle.X / BoxGrid) * BoxGrid, Math.Round(middle.Y / BoxGrid) * BoxGrid, box.Size.X, box.Size.Y));
            }
        }

        if (!boxes.SequenceEqual(_sentBoxes))
        {
            _sentBoxes = [.. boxes];
            _framesSinceSent = 0;
            Reserved(_sentBoxes);
        }
    }
}
