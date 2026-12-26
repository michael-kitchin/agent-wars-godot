using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the title screen, the new-game screen and the hosted lobby.</summary>
/// <remarks>
/// <para>Purpose: Stages the shots that need no match: the title screen, the new-game screen with its Global and Regional tabs, a commander row, the commander popover, the Start game button and the multiplayer lobby.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots.</para>
/// <para>Expected outcome: <see cref="CanTry"/> turns true once the screen is shown. The title, the preview shots and the lobby are full-window pictures. The others crop one control.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ScreenDocShots : IDocShotScene
{
    private readonly DocShot _shot;
    private readonly LaunchPanelOpener _popover = new(LaunchPanel.Commander);
    private readonly RegionPick _region = new();

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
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
        DocShot.TitleScreen => DocShotParts.Shown<Control>(tree, "Title") is not null,
        DocShot.SplashScreen => tree.Root.FindChild("StartupSplash", true, false) is StartupSplash { LogoDrawn: true },
        DocShot.NewGameGlobal => StartButton(tree) is not null && Preview(tree) is { IsDrawn: true },
        DocShot.NetworkLobby => DocShotParts.Shown<Control>(tree, NetworkLobbyScreen.NodeName) is not null,
        DocShot.ModelPopover => _popover.CanTry(tree),
        _ => StartButton(tree) is not null,
    };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        switch (_shot)
        {
            case DocShot.ModelPopover:
                return _popover.TryOpen(tree);
            case DocShot.RegionalPreview:
                return _region.Step(tree);
            default:
                return true;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.StartButton => DocShotParts.RectOf(StartButton(tree) is { } button ? button.GetParent()?.GetParent() as MarginContainer ?? (Control)button : null),
        DocShot.NoModelButton => DocShotParts.RectOf(DocShotParts.ButtonWithText(tree, "Lobby", "Select Model")),
        DocShot.ModelPopover => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "CommanderPopover")),
        _ => null,
    };

    private static LobbyPreview? Preview(SceneTree tree) => tree.Root.FindChild("Preview", true, false) as LobbyPreview;

    private static Button? StartButton(SceneTree tree) => DocShotParts.ButtonWithText(tree, "Lobby", "Start game");
}
