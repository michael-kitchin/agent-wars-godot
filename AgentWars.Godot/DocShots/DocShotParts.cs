using AgentWars.Godot.Chrome;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>Finds and presses the controls that documentation shots stage.</summary>
/// <remarks>
/// <para>Purpose: The scenes of <c>docshot=</c> find controls by name or text in the scene tree, because the client keeps no handle to them, and press them with the signal a player's click raises.</para>
/// <para>When to use: By the scene classes of <see cref="IDocShotScene"/>.</para>
/// <para>Expected outcome: A control that is not shown yet gives null, so a scene waits for it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class DocShotParts
{
    /// <summary>Finds a visible control by its node name.</summary>
    /// <remarks>
    /// <para>Purpose: Locates named controls such as the console or the game menu.</para>
    /// <para>When to use: Each frame while a shot waits.</para>
    /// <para>Expected outcome: The first control of that name and type that is visible in the tree, else null. A hidden control of the same name is skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    /// <param name="name">The node name.</param>
    public static T? Shown<T>(SceneTree tree, string name)
        where T : Control => tree.Root.FindChildren(name, string.Empty, true, false).OfType<T>().FirstOrDefault(found => found.IsVisibleInTree());

    /// <summary>Folds the console of a match, so that it does not cover the map.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match opens with the console unfolded on Command, over the part of the map that a shot aims and clicks.</para>
    /// <para>When to use: While a shot of a loaded match is staged, unless the console is what it shows.</para>
    /// <para>Expected outcome: The console is folded and keeps its tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public static void FoldConsole(SceneTree tree) => Shown<ConsoleFrame>(tree, "Console")?.FoldKeepingTab();

    /// <summary>Finds a visible button by its text under a named screen.</summary>
    /// <remarks>
    /// <para>Purpose: Locates buttons such as Start game or Regional.</para>
    /// <para>When to use: Each frame while a shot waits.</para>
    /// <para>Expected outcome: The first such button that is visible, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    /// <param name="screen">The node name of the screen to search in.</param>
    /// <param name="text">The button's text.</param>
    public static Button? ButtonWithText(SceneTree tree, string screen, string text) =>
        Shown<Control>(tree, screen)?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(button => button.Text == text && button.IsVisibleInTree());

    /// <summary>Presses a button as a click would.</summary>
    /// <remarks>
    /// <para>Purpose: Raises the pressed signal that the client's handlers listen to.</para>
    /// <para>When to use: Once for each step of a shot.</para>
    /// <para>Expected outcome: The handler runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    public static void Press(BaseButton button) => button.EmitSignal(BaseButton.SignalName.Pressed);

    /// <summary>Whether a shot has moved the pointer.</summary>
    /// <remarks>
    /// <para>Purpose: The director parks the pointer out of the way until a shot moves it on purpose.</para>
    /// <para>When to use: Read by <see cref="DocShotDirector"/>.</para>
    /// <para>Expected outcome: False until <see cref="MoveMouse"/> is called. One shot runs in a process, so it is never reset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static bool PointerMoved { get; private set; }

    /// <summary>Moves the pointer over a point of the window, as a hand would.</summary>
    /// <remarks>
    /// <para>Purpose: Hover tips and previews follow the pointer, so a shot warps the pointer into the window and sends the motion to the viewport's own input.</para>
    /// <para>When to use: Once for each hover a shot needs.</para>
    /// <para>Expected outcome: The control or map under the point sees a motion event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport.</param>
    /// <param name="at">The point in window pixels.</param>
    public static void MoveMouse(Viewport viewport, Vector2 at)
    {
        PointerMoved = true;
        // The map reads the pointer from the window, so the pointer is warped there, and the motion event tells the controls.
        Input.WarpMouse(at);
        var motion = new InputEventMouseMotion { Position = at, GlobalPosition = at };
        viewport.PushInput(motion);
        GC.KeepAlive(motion);
    }

    /// <summary>Clicks a point of the window with the left button, as a hand would.</summary>
    /// <remarks>
    /// <para>Purpose: Selecting on the map goes through the map input's own gesture rules, so a shot clicks and does not call the model.</para>
    /// <para>When to use: Once for each click a shot needs. A double-click is two calls with a few frames between.</para>
    /// <para>Expected outcome: The press and the release reach whatever is under the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport.</param>
    /// <param name="at">The point in window pixels.</param>
    /// <param name="second">Whether this click is the second of a double-click.</param>
    public static void Click(Viewport viewport, Vector2 at, bool second = false)
    {
        MoveMouse(viewport, at);
        var press = new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = second, ButtonMask = MouseButtonMask.Left };
        viewport.PushInput(press);
        GC.KeepAlive(press);
        var release = new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = false };
        viewport.PushInput(release);
        GC.KeepAlive(release);
    }

    /// <summary>The rectangle of a control in window pixels, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The crop rectangle of a picture.</para>
    /// <para>When to use: By <see cref="IDocShotScene.CropRect"/>.</para>
    /// <para>Expected outcome: The control's global rectangle, or null for a missing control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    public static Rect2I? RectOf(Control? control) => control is null ? null : Whole(control.GetGlobalRect());

    /// <summary>The smallest rectangle that holds all the controls, or null when one is missing.</summary>
    /// <remarks>
    /// <para>Purpose: A picture of two controls that sit apart, such as the status line and Ready.</para>
    /// <para>When to use: By <see cref="IDocShotScene.CropRect"/>.</para>
    /// <para>Expected outcome: The union of their rectangles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="controls">The controls.</param>
    public static Rect2I? UnionOf(params Control?[] controls)
    {
        if (controls.Any(control => control is null))
        {
            return null;
        }

        Rect2 union = controls[0]!.GetGlobalRect();
        foreach (Control? control in controls.Skip(1))
        {
            union = union.Merge(control!.GetGlobalRect());
        }

        return Whole(union);
    }

    private static Rect2I Whole(Rect2 rect) => new((int)MathF.Floor(rect.Position.X), (int)MathF.Floor(rect.Position.Y), (int)MathF.Ceiling(rect.Size.X), (int)MathF.Ceiling(rect.Size.Y));
}
