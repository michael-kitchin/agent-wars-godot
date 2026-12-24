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
