using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Keeps every button of the interface at least as large as the randomize button.</summary>
/// <remarks>
/// <para>Purpose: A theme cannot hold a least size for a button and about seventy places make buttons, so one hook on the scene tree raises each button's least size to <see cref="ChromeMetrics.ButtonSide"/> and keeps it there when code sets a smaller size later.</para>
/// <para>When to use: Install it once, in <c>Main</c>, before the first screen is added.</para>
/// <para>Expected outcome: Every <see cref="Button"/> and <see cref="OptionButton"/> that enters the tree is at least <see cref="ChromeMetrics.ButtonSide"/> square, or <see cref="ChromeMetrics.PopupButtonSide"/> in a pop-up, and only its least size changes: no size flag or stretch is set, so a container shares its room as before.</para>
/// <para>Exceptions: Check boxes, check buttons and the buttons in <see cref="FreeGroup"/> keep their own size.</para>
/// </remarks>
internal static class ButtonFloor
{
    /// <summary>The group of a button that keeps its own size, such as a marker drawn on the map.</summary>
    public const string FreeGroup = "ButtonFloorFree";

    /// <summary>The group of the unit and build pop-ups, whose buttons have the smaller floor of <see cref="ChromeMetrics.PopupButtonSide"/>.</summary>
    public const string PopupGroup = "ButtonFloorPopup";

    /// <summary>The meta key that marks a button the hook already watches.</summary>
    private const string WatchedKey = "button_floor";

    /// <summary>Starts watching the tree for buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Raises every button that enters the tree.</para>
    /// <para>When to use: Once, when the client starts.</para>
    /// <para>Expected outcome: Each new button gets the floor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public static void Install(SceneTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        tree.NodeAdded += OnNodeAdded;
    }

    /// <summary>Tells whether the floor applies to a button.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that says which buttons are left out.</para>
    /// <para>When to use: By the hook and by tests of it.</para>
    /// <para>Expected outcome: False for check boxes, check buttons and buttons in <see cref="FreeGroup"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    public static bool Applies(Button button)
    {
        return button is not CheckBox and not CheckButton && !button.IsInGroup(FreeGroup);
    }

    /// <summary>Handles a node that entered the tree.</summary>
    /// <remarks>
    /// <para>Purpose: Raises a button's least size and starts watching it.</para>
    /// <para>When to use: Called by the tree for every node, so the first test returns at once for anything but a button.</para>
    /// <para>Expected outcome: A button has the floor and one watcher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    private static void OnNodeAdded(Node node)
    {
        if (node is not Button button || !Applies(button) || button.HasMeta(WatchedKey))
        {
            return;
        }

        button.SetMeta(WatchedKey, true);
        Raise(button);
        button.MinimumSizeChanged += () => Raise(button);
    }

    /// <summary>Raises a button's least size when it is below the floor.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the size only when it changes, so the signal that the write raises ends at once.</para>
    /// <para>When to use: When a button enters the tree and when its least size changes.</para>
    /// <para>Expected outcome: The button's custom least size is at least the floor of its place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    private static void Raise(Button button)
    {
        if (!GodotObject.IsInstanceValid(button))
        {
            return;
        }

        Vector2 own = button.CustomMinimumSize;
        (double width, double height) = ChromeMetrics.ButtonFloor(own.X, own.Y, InPopup(button) ? ChromeMetrics.PopupButtonSide : ChromeMetrics.ButtonSide);
        if (own.X < (float)width || own.Y < (float)height || float.IsNaN(own.X) || float.IsNaN(own.Y))
        {
            button.CustomMinimumSize = new Vector2((float)width, (float)height);
        }
    }

    /// <summary>Tells whether a button stands in a unit or build pop-up, or is one of the pop-ups' small buttons itself.</summary>
    /// <remarks>
    /// <para>Purpose: The walk starts at the button, so a close button that joins <see cref="PopupGroup"/> itself, as on a toast, takes the smaller floor too.</para>
    /// <para>When to use: By <see cref="Raise"/>.</para>
    /// <para>Expected outcome: True when the button or an ancestor is in <see cref="PopupGroup"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    private static bool InPopup(Button button)
    {
        for (Node? node = button; node is not null; node = node.GetParent())
        {
            if (node.IsInGroup(PopupGroup))
            {
                return true;
            }
        }

        return false;
    }
}
