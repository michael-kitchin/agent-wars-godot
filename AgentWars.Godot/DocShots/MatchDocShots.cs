using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of a loaded match: the console's tabs, its Ready control, the game menu and the opening view.</summary>
/// <remarks>
/// <para>Purpose: Presses the rail button or the menu button that a player would, and names the control to crop.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, once the client has drawn the match.</para>
/// <para>Expected outcome: <see cref="CanTry"/> turns true once the chrome of the match exists. Each press happens once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchDocShots : IDocShotScene
{
    private readonly DocShot _shot;
    private bool _pressed;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has pressed nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public MatchDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => DocShotParts.Shown<Control>(tree, "Console") is not null && DocShotParts.Shown<Button>(tree, "GameMenuButton") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        // The toast that says which saved match was loaded names a scratch file, and it is no part of any picture.
        foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
        {
            toast.Visible = false;
        }

        switch (_shot)
        {
            case DocShot.CommandTab:
            case DocShot.ReadyDoneOpen:
                // A saved match that is opened again shows the Command tab by itself, and the rail button would close it.
                if (DocShotParts.Shown<Control>(tree, "CommandersTab") is not null)
                {
                    return true;
                }

                PressOnce(DocShotParts.Shown<Button>(tree, "Command"));
                return false;
            case DocShot.SaveLoadMenu:
                return PressOnce(DocShotParts.Shown<Button>(tree, "GameMenuButton")) && DocShotParts.Shown<Control>(tree, "GameMenu") is not null;
            default:
                return true;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.CommandTab => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "Console")),
        DocShot.SaveLoadMenu => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "GameMenu")),
        DocShot.ReadyDoneOpen => DocShotParts.RectOf(WideReadyButton(tree)?.GetParent<Control>()),
        _ => null,
    };

    // The console's own Ready control is the wide one. A round copy of it sits on the map's corner.
    private static ReadyButton? WideReadyButton(SceneTree tree) =>
        tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>().Where(button => button.IsVisibleInTree()).OrderByDescending(button => button.Size.X).FirstOrDefault();

    private bool PressOnce(Button? button)
    {
        if (button is not null && !_pressed)
        {
            _pressed = true;
            DocShotParts.Press(button);
        }

        return _pressed;
    }
}
