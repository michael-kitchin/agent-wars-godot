using AgentWars.Godot.Chrome;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shot of the list of tactical battles that Ready offers.</summary>
/// <remarks>
/// <para>Purpose: <c>tactical-battle-dialog</c> presses Ready in a saved match whose seat has a contested hex and waits for the Tactical Battles list. A beat of a battle has no shot, because the battles of scripted commanders end quiet with no dice.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, with the sample battle file.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the list or the battle stands. Each press happens once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleDocShots : IDocShotScene
{
    private bool _pressed;

    /// <inheritdoc />
    public int FrameLimit => 7200;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        DocShotParts.FoldConsole(tree);
        foreach (MapToast toast in tree.Root.FindChildren("*", string.Empty, true, false).OfType<MapToast>())
        {
            toast.Visible = false;
        }

        if (!_pressed && WideReady(tree) is { } ready)
        {
            _pressed = true;
            DocShotParts.Press(ready);
        }

        return DocShotParts.Shown<Control>(tree, "BattleList") is not null;
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) =>
        DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "BattleList")?.FindChildren("*", "PanelContainer", true, false).OfType<PanelContainer>().FirstOrDefault());

    private static ReadyButton? WideReady(SceneTree tree) =>
        tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>().Where(button => button.IsVisibleInTree() && !button.Disabled).OrderByDescending(button => button.Size.X).FirstOrDefault();
}
