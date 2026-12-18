using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The magnifier buttons that start a battle on a contested hex.</summary>
/// <remarks>
/// <para>Purpose: The second way into a battle besides the list. Each button sits in the lower band of its hex, as the build markers do, and carries the reference's tip.</para>
/// <para>When to use: One for a match. <see cref="SetMarkers"/> says where.</para>
/// <para>Expected outcome: <see cref="Pressed"/> is raised with the hex and whether Shift was held.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleMarkerLayer : Control
{
    private const float BandShare = 0.24f;

    private readonly List<Button> _pool = [];

    private readonly Dictionary<Button, HexCell> _cells = [];

    private ImmutableArray<HexCell> _markers = [];

    /// <summary>Gives the screen point of a hex, or null when it is off the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The buttons follow the map.</para>
    /// <para>When to use: Set once when the map is attached.</para>
    /// <para>Expected outcome: Called each frame for each marker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<HexCell, Vector2?>? ScreenOf { get; set; }

    /// <summary>Gives the right edge of the map's visible part.</summary>
    /// <remarks>
    /// <para>Purpose: A button behind the console is hidden.</para>
    /// <para>When to use: Set once.</para>
    /// <para>Expected outcome: Read each frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<float>? RightEdge { get; set; }

    /// <summary>Raised when a marker is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the click to <see cref="BattleEntry"/>.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The hex and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell, bool>? Pressed;

    /// <summary>Lets clicks pass except on a button.</summary>
    /// <remarks>
    /// <para>Purpose: The layer covers the screen and must not stop the map's input.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A full-screen layer that ignores the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Shows the buttons for these hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses a pool of buttons.</para>
    /// <para>When to use: When the set of hexes changes.</para>
    /// <para>Expected outcome: One visible button for each hex, placed on the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="markers">The hexes.</param>
    public void SetMarkers(ImmutableArray<HexCell> markers)
    {
        _markers = markers;
        for (int index = 0; index < markers.Length; index++)
        {
            if (index == _pool.Count)
            {
                _pool.Add(NewButton());
            }

            _cells[_pool[index]] = markers[index];
        }

        for (int index = markers.Length; index < _pool.Count; index++)
        {
            _pool[index].Visible = false;
        }

        Follow();
    }

    /// <summary>Tells whether a screen point is on a button.</summary>
    /// <remarks>
    /// <para>Purpose: A click on a button must not close the build popup twice or select a unit.</para>
    /// <para>When to use: By the click routing.</para>
    /// <para>Expected outcome: True on a visible button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="point">The point.</param>
    public bool HoldsPoint(Vector2 point) => _pool.Any(button => button.Visible && button.GetGlobalRect().HasPoint(point));

    /// <summary>Keeps the buttons on their hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The camera moves.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Buttons follow the hexes while there are any.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The frame's time.</param>
    public override void _Process(double delta)
    {
        if (!_markers.IsEmpty)
        {
            Follow();
        }
    }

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
            if (ScreenOf(_markers[index]) is not { } at)
            {
                button.Visible = false;
                continue;
            }

            HexCell neighbour = HexGrid.Disk(_markers[index], 1).First(candidate => candidate != _markers[index]);
            at += new Vector2(0f, BandShare * (ScreenOf(neighbour) is { } other ? at.DistanceTo(other) : 40f));
            Vector2 size = button.GetCombinedMinimumSize();
            button.Size = size;
            button.Position = at - (size / 2f);
            button.Visible = at.X > 0f && at.X < right && at.Y > TopBar.BarHeight && at.Y < window.Y;
        }
    }

    private Button NewButton()
    {
        var button = new Button { Icon = ChromeIcons.Magnifier, FocusMode = FocusModeEnum.None, MouseFilter = MouseFilterEnum.Stop, Visible = false, Name = "BattleMarker" };
        button.SetTip(BattleControlTips.TacticalEntry);
        Color face = ChromeTheme.ToColor(ChromeColors.ButtonFace);
        Color rim = ChromeTheme.ToColor(ChromeColors.ButtonBorder);
        foreach (string state in new[] { "normal", "pressed", "focus", "hover" })
        {
            var box = new StyleBoxFlat { BgColor = state == "hover" ? face.Lightened(0.15f) : face, BorderColor = rim, ContentMarginLeft = 4f, ContentMarginRight = 4f, ContentMarginTop = 2f, ContentMarginBottom = 2f, ShadowColor = new Color(0f, 0f, 0f, 0.18f), ShadowSize = 2 };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(3);
            button.AddThemeStyleboxOverride(state, box);
        }

        button.Pressed += () => Pressed?.Invoke(_cells[button], global::Godot.Input.IsKeyPressed(global::Godot.Key.Shift));
        AddChild(button);
        return button;
    }
}
