using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The invisible buttons that open the build popup from the panels on the map.</summary>
/// <remarks>
/// <para>Purpose: Each <see cref="BuildMarker"/> is drawn as a panel in the world (<see cref="BuildPanelLayer"/>), and here as a button with no face that covers the panel's face on the screen, so presses, Shift, tips and the popup's outside press work as they did for the drawn markers.</para>
/// <para>When to use: The chrome adds one over the map and feeds it the markers each time the view or the selection changes.</para>
/// <para>Expected outcome: A press raises <see cref="Pressed"/> with the hex and whether Shift was held. The layer itself ignores the mouse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildMarkerLayer : Control
{
    /// <summary>The markers' buttons, in use first.</summary>
    private readonly List<BuildMarkerButton> _pool = [];

    /// <summary>The markers on show.</summary>
    private ImmutableArray<BuildMarker> _markers = [];

    /// <summary>Whether a press is taken now. Dice chips stop it.</summary>
    private bool _pressable = true;

    /// <summary>The map that the panels stand on, or null before it is built.</summary>
    public BuildStage? Stage { get; set; }

    /// <summary>The right edge of the map, where the console begins.</summary>
    public Func<float>? RightEdge { get; set; }

    /// <summary>Raised when a panel is pressed, with its hex and whether Shift was held.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies the click rules of the build selection.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell, bool>? Pressed;

    /// <summary>Lays the layer over the whole window and lets the mouse pass.</summary>
    /// <remarks>
    /// <para>Purpose: Only the buttons take clicks.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A full-window layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Gives where a hex's panel is on the screen, or its ground when it shows none.</summary>
    /// <param name="cell">The hex.</param>
    /// <returns>The point, or null behind the camera and before the map is built.</returns>
    public Vector2? ScreenOf(HexCell cell) =>
        Stage is { } stage ? Box(stage, cell)?.GetCenter() ?? stage.GroundOf(cell) : null;

    /// <summary>Sets the markers, which the panels show and the buttons cover.</summary>
    /// <param name="markers">Every marker, at every zoom.</param>
    /// <param name="pressable">Whether presses are taken now.</param>
    public void SetMarkers(ImmutableArray<BuildMarker> markers, bool pressable)
    {
        _markers = markers;
        _pressable = pressable;
        Stage?.Panels.SetMarkers(markers);
        for (int index = 0; index < markers.Length; index++)
        {
            if (index == _pool.Count)
            {
                _pool.Add(NewButton());
            }

            BuildMarkerButton button = _pool[index];
            BuildMarker marker = markers[index];
            button.Cell = marker.Cell;

            // The text is never drawn: the documentation pictures read the hex's production from it.
            button.Text = marker.Text;
            button.SetTip(marker.Tip);
        }

        for (int index = markers.Length; index < _pool.Count; index++)
        {
            _pool[index].Visible = false;
        }

        Follow();
    }

    /// <summary>Tells whether a point is on a panel that offers something.</summary>
    /// <remarks>
    /// <para>Purpose: A press on a panel must not close the open popup, as <c>isBuildPopupOrEntryTarget</c> allows.</para>
    /// <para>When to use: By the popup layer before it closes on an outside press.</para>
    /// <para>Expected outcome: True when a visible button holds the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point in the window.</param>
    public bool HoldsPoint(Vector2 point) => _pool.Any(button => button.Visible && button.GetGlobalRect().HasPoint(point) && Takes(button.Cell, point));

    /// <summary>Moves the buttons with the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Each button stays on its panel.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Positions are current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!_markers.IsEmpty)
        {
            Follow();
        }
    }

    /// <summary>How far, in world units, the ground may lie in front of a panel's face and still let it take the press, for a panel whose foot is on a slope.</summary>
    private const double GroundSlack = 0.05;

    /// <summary>Gives a hex's panel box on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The buttons cover the projected panel faces.</para>
    /// <para>When to use: Each frame that a button follows its panel.</para>
    /// <para>Expected outcome: The box, or null when the panel does not stand or no camera is current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stage">The map's parts.</param>
    /// <param name="cell">The hex.</param>
    /// <returns>The box, or null.</returns>
    private static Rect2? Box(BuildStage stage, HexCell cell) =>
        stage.Rig.GetViewport().GetCamera3D() is { } camera ? stage.Panels.ScreenBox(cell, camera) : null;

    /// <summary>Tells whether a point is on a hex's panel face with nothing nearer.</summary>
    /// <remarks>
    /// <para>Purpose: A nearer piece, a nearer panel or ground in front, such as a ridge, takes the press instead.</para>
    /// <para>When to use: By the buttons and <see cref="HoldsPoint"/>.</para>
    /// <para>Expected outcome: True when the panel of the hex is the first thing under the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the button.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>Whether the button takes the press.</returns>
    private bool Takes(HexCell cell, Vector2 point)
    {
        if (Stage is not { } stage)
        {
            return false;
        }

        GroundRayStart ray = stage.Rig.RayAt(point);
        return stage.Panels.Pick(ray) is { } hit && hit.Cell == cell && !(stage.PieceDistance(ray) < hit.Distance) && !(stage.GroundDistance(ray) < hit.Distance - GroundSlack);
    }

    /// <summary>Puts each button over its panel, and hides it under the console or off the window.</summary>
    private void Follow()
    {
        if (Stage is not { } stage)
        {
            return;
        }

        Vector2 window = Size;
        float right = RightEdge?.Invoke() ?? window.X;
        for (int index = 0; index < _markers.Length; index++)
        {
            BuildMarkerButton button = _pool[index];
            if (!_pressable || Box(stage, _markers[index].Cell) is not { } box)
            {
                button.Visible = false;
                continue;
            }

            button.Rig = stage.Rig;
            button.Position = box.Position;
            button.Size = box.Size;
            Vector2 at = box.GetCenter();
            button.Visible = at.X > 0f && at.X < right && at.Y > TopBar.BarHeight && at.Y < window.Y;
        }
    }

    /// <summary>Makes a button with no face that takes clicks and has no focus.</summary>
    private BuildMarkerButton NewButton()
    {
        var button = new BuildMarkerButton { FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false, Visible = false, Name = "BuildMarker", ClipText = true, Takes = Takes };
        button.AddToGroup(ButtonFloor.FreeGroup);
        button.AddThemeFontSizeOverride("font_size", 1);
        foreach (string state in new[] { "normal", "pressed", "focus", "hover", "hover_pressed", "disabled" })
        {
            button.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }

        foreach (string color in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
        {
            button.AddThemeColorOverride(color, Colors.Transparent);
        }

        button.Pressed += () =>
        {
            if (!button.Dragged)
            {
                Pressed?.Invoke(button.Cell, global::Godot.Input.IsKeyPressed(global::Godot.Key.Shift));
            }
        };
        AddChild(button);
        return button;
    }
}
