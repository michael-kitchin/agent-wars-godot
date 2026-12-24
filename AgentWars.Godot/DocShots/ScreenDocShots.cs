using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the title screen and the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Stages the shots that need no match: the title screen, the new-game screen and its Start game button.</para>
/// <para>When to use: <see cref="DocShotDirector"/> makes one for these shots.</para>
/// <para>Expected outcome: <see cref="CanTry"/> turns true once the screen is shown. The title and the whole new-game screen are full-window pictures. The Start game button crops its footer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ScreenDocShots : IDocShotScene
{
    private readonly DocShot _shot;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by the director.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public ScreenDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => _shot switch
    {
        DocShot.TitleScreen => ShownScreen(tree, "Title") is not null,
        DocShot.NewGameGlobal => StartButton(tree) is not null && tree.Root.FindChild("Preview", true, false) is LobbyPreview { IsDrawn: true },
        _ => StartButton(tree) is not null,
    };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree) => true;

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree)
    {
        if (_shot != DocShot.StartButton || StartButton(tree) is not { } button)
        {
            return null;
        }

        // The footer pads the button, and the reference's picture shows that padding.
        Control box = button.GetParent()?.GetParent() is MarginContainer padded ? padded : button;
        Rect2 rect = box.GetGlobalRect();
        return new Rect2I((int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y);
    }

    private static Control? ShownScreen(SceneTree tree, string name) => tree.Root.FindChild(name, true, false) is Control { Visible: true } screen && screen.IsVisibleInTree() ? screen : null;

    private static Button? StartButton(SceneTree tree) =>
        ShownScreen(tree, "Lobby")?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(button => button.Text == "Start game" && button.IsVisibleInTree());
}
