using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The buttons over the map that open a hex's build popup.</summary>
/// <remarks>
/// <para>Purpose: Draws each <see cref="BuildMarker"/> as a small teal button with the hex's production text, as <c>.build-entry-btn</c> does: 10 px bold text, a 1 px light teal edge, a 2 px radius, and a brighter teal with a white edge while its popup is the open one. The buttons are pooled controls that follow their hex on the screen, so they read and click well at every camera angle.</para>
/// <para>When to use: The chrome adds one over the map and feeds it the markers each time the view, the selection or the zoom changes.</para>
/// <para>Expected outcome: A press raises <see cref="Pressed"/> with the hex and whether Shift was held. The layer itself ignores the mouse.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BuildMarkerLayer : Control
{
    /// <summary>How far down a marker sits on a hex that a unit or glyph shares, as a share of the hex's width on the screen.</summary>
    private const float BandShare = 0.24f;

    /// <summary>The font size of a marker, in pixels.</summary>
    private const int FontSize = 15;

    /// <summary>The markers' buttons, in use first.</summary>
    private readonly List<BuildMarkerButton> _pool = [];

    /// <summary>Cuts the coins and stems out of the markers.</summary>
    private readonly CoinMask _mask = new();

    /// <summary>The markers on show.</summary>
    private ImmutableArray<BuildMarker> _markers = [];

    /// <summary>The hex of each button in use.</summary>
    private readonly Dictionary<Button, HexCell> _cells = [];

    /// <summary>Where a hex is on the screen, or null when it is behind the camera.</summary>
    public Func<HexCell, Vector2?>? ScreenOf { get; set; }

    /// <summary>Whether the text lowers on every hex, as while T is held.</summary>
    public bool Lowered { get; set; }

    /// <summary>The right edge of the map, where the console begins.</summary>
    public Func<float>? RightEdge { get; set; }

    /// <summary>Raised when a marker is pressed, with its hex and whether Shift was held.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies the click rules of the build selection.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell, bool>? Pressed;

    /// <summary>Raised with the markers' screen boxes when their set or their rounded positions change.</summary>
    /// <remarks>
    /// <para>Purpose: Place names keep clear of the build markers. A moving camera changes the positions every frame, so the event waits at least six frames between two calls.</para>
    /// <para>When to use: Subscribe once, when the map is attached.</para>
    /// <para>Expected outcome: The boxes of the markers that show, centered, in screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<IReadOnlyList<AgentWars.Presentation.Names.PlaceNameBox>>? BoxesChanged;

    /// <summary>The boxes that were last sent, rounded.</summary>
    private AgentWars.Presentation.Names.PlaceNameBox[] _sentBoxes = [];

    /// <summary>The frames since the boxes were last sent.</summary>
    private int _framesSinceSent = BoxGapFrames;

    /// <summary>The fewest frames between two sends of the boxes.</summary>
    private const int BoxGapFrames = 6;

    /// <summary>The grid that box positions are rounded to, in pixels, so a slow drift is not a change.</summary>
    private const float BoxGrid = 4f;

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

    /// <summary>Sets the markers to show.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the button text and edge, and hides the buttons that are no longer needed.</para>
    /// <para>When to use: When the view, the selection or the zoom changes.</para>
    /// <para>Expected outcome: One button for each marker, in place at the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="markers">The markers.</param>
    public void SetMarkers(ImmutableArray<BuildMarker> markers)
    {
        _markers = markers;
        _cells.Clear();
        for (int index = 0; index < markers.Length; index++)
        {
            if (index == _pool.Count)
            {
                _pool.Add(NewButton());
            }

            Button button = _pool[index];
            BuildMarker marker = markers[index];
            _cells[button] = marker.Cell;
            button.Text = marker.Text;
            button.SetTip(marker.Tip);
            Look(button, marker);
        }

        for (int index = markers.Length; index < _pool.Count; index++)
        {
            _pool[index].Visible = false;
        }

        Follow();
    }

    /// <summary>Tells whether a point is on a marker.</summary>
    /// <remarks>
    /// <para>Purpose: A press on a marker must not close the open popup, as <c>isBuildPopupOrEntryTarget</c> allows.</para>
    /// <para>When to use: By the popup layer before it closes on an outside press.</para>
    /// <para>Expected outcome: True when a visible marker holds the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point in the window.</param>
    public bool HoldsPoint(Vector2 point) => !_mask.Covers(point) && _pool.Any(button => button.Visible && button.GetGlobalRect().HasPoint(point));

    /// <summary>Moves the buttons with the camera.</summary>
    /// <remarks>
    /// <para>Purpose: Each marker stays on its hex.</para>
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

    /// <summary>Puts each button over its hex.</summary>
    /// <remarks>
    /// <para>Purpose: Centers the button on the hex, lower when a unit or glyph shares the hex or T is held, and hides it when the hex is behind the camera, under the console or off the window.</para>
    /// <para>When to use: By <see cref="SetMarkers"/> and each frame.</para>
    /// <para>Expected outcome: Buttons in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Follow()
    {
        if (ScreenOf is null)
        {
            return;
        }

        Vector2 window = Size;
        float right = RightEdge?.Invoke() ?? window.X;
        for (int index = 0; index < _markers.Length; index++)
        {
            Button button = _pool[index];
            BuildMarker marker = _markers[index];
            if (ScreenOf(marker.Cell) is not { } at)
            {
                button.Visible = false;
                continue;
            }

            if (marker.Crowded || (Lowered && !marker.IsHire))
            {
                at += new Vector2(0f, BandShare * Span(marker.Cell, at));
            }

            Vector2 size = button.GetCombinedMinimumSize();
            button.Size = size;
            button.Position = at - (size / 2f);
            button.Visible = at.X > 0f && at.X < right && at.Y > TopBar.BarHeight && at.Y < window.Y;
        }

        // The coins are cut only near the markers that show, so far coins take no slot of the mask.
        Rect2 near = default;
        foreach (Button button in _pool)
        {
            if (button.Visible)
            {
                near = near.Size == Vector2.Zero ? button.GetRect() : near.Merge(button.GetRect());
            }
        }

        _mask.Update(this, near);
        SendBoxes();
    }

    /// <summary>Tells the listener where the visible markers are, when that changed and the gap has passed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets place names keep clear of the markers without a recount each frame.</para>
    /// <para>When to use: After the markers were placed.</para>
    /// <para>Expected outcome: One call when the rounded boxes differ from the last sent, at most once in six frames.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void SendBoxes()
    {
        if (BoxesChanged is null)
        {
            return;
        }

        _framesSinceSent++;
        AgentWars.Presentation.Names.PlaceNameBox[] boxes = [.. _pool.Where(button => button.Visible).Select(button => new AgentWars.Presentation.Names.PlaceNameBox(
            Math.Round((button.Position.X + (button.Size.X / 2f)) / BoxGrid) * BoxGrid,
            Math.Round((button.Position.Y + (button.Size.Y / 2f)) / BoxGrid) * BoxGrid,
            button.Size.X,
            button.Size.Y))];
        if (_framesSinceSent < BoxGapFrames || boxes.SequenceEqual(_sentBoxes))
        {
            return;
        }

        _sentBoxes = boxes;
        _framesSinceSent = 0;
        BoxesChanged(boxes);
    }

    /// <summary>Estimates how wide a hex is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The lowered text moves by a share of it.</para>
    /// <para>When to use: By <see cref="Follow"/> for a crowded hex.</para>
    /// <para>Expected outcome: The distance to a neighbouring hex's center, or 40 when none shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="at">The hex's center on the screen.</param>
    private float Span(HexCell cell, Vector2 at)
    {
        HexCell neighbour = HexGrid.Disk(cell, 1).First(candidate => candidate != cell);
        return ScreenOf!(neighbour) is { } other ? at.DistanceTo(other) : 40f;
    }

    /// <summary>Makes a marker's button.</summary>
    /// <remarks>
    /// <para>Purpose: The button takes clicks, has no focus, and carries the press.</para>
    /// <para>When to use: When the pool needs another.</para>
    /// <para>Expected outcome: A button added to the layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BuildMarkerButton NewButton()
    {
        var button = new BuildMarkerButton(_mask) { FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, Visible = false, Name = "BuildMarker", Material = _mask.Material };
        button.AddToGroup(ButtonFloor.FreeGroup);
        button.AddThemeFontSizeOverride("font_size", FontSize);
        button.AddThemeFontOverride("font", ChromeTheme.Bold);
        button.Pressed += () => Pressed?.Invoke(_cells[button], global::Godot.Input.IsKeyPressed(global::Godot.Key.Shift));
        AddChild(button);
        return button;
    }

    /// <summary>Gives a button its face.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's teal button, brighter and white-edged while selected.</para>
    /// <para>When to use: By <see cref="SetMarkers"/>.</para>
    /// <para>Expected outcome: The button reads as the reference's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="marker">The marker: selected ones are brighter and white-edged, and a Hire marker swaps its face and border.</param>
    private static void Look(Button button, BuildMarker marker)
    {
        Color teal = ChromeTheme.ToColor(ChromeColors.ButtonFace);
        Color rim = ChromeTheme.ToColor(ChromeColors.ButtonBorder);
        Color face = marker.Selected ? new Color("1D8A82") : marker.IsHire ? rim : teal;
        Color edge = marker.Selected ? Colors.White : marker.IsHire ? teal : rim;
        foreach (string state in new[] { "normal", "pressed", "focus", "hover" })
        {
            bool swapped = marker.IsHire && state is "hover" or "pressed";
            Color shown = swapped ? teal : state == "hover" ? face.Lightened(0.15f) : face;
            var box = new StyleBoxFlat { BgColor = shown, BorderColor = swapped ? rim : edge, ContentMarginLeft = 7f, ContentMarginRight = 7f, ContentMarginTop = 1.5f, ContentMarginBottom = 1.5f, ShadowColor = new Color(0f, 0f, 0f, 0.18f), ShadowSize = 2 };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(3);
            button.AddThemeStyleboxOverride(state, box);
        }

        Color text = marker.IsHire ? teal : Colors.White;
        button.AddThemeColorOverride("font_color", text);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Colors.White);
    }
}
